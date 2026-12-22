using Dapper;
using Flecto.Core.Enums;
using Flecto.Core.Models.Select;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Flecto.Dapper.IntegrationTests.Fixtures;

/// <summary>
/// Starts one PostgreSQL container for all tests and fills it with a small read-only data set.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Table = "products";

    /// <summary>Row 6 has NULL in every column except id.</summary>
    private const string Seed = """
        CREATE TABLE products (
            id            INT PRIMARY KEY,
            guid          UUID,
            name          TEXT,
            price         NUMERIC(18,2),
            weight        DOUBLE PRECISION,
            is_active     BOOLEAN,
            status_name   TEXT,
            status_value  INT,
            status_vstr   TEXT,
            flags         INT,
            created_at    TIMESTAMPTZ,
            data          JSONB
        );

        INSERT INTO products VALUES
        (1, '00000000-0000-0000-0000-000000000001', 'Apple',     10.50, 1.5, TRUE,  'Active',   1, '1', 1, '2025-01-01Z', '{"color":"red",   "stock":5,  "info":{"active":true}}'),
        (2, '00000000-0000-0000-0000-000000000002', 'apple pie', 20.00, 2.5, FALSE, 'Active',   1, '1', 2, '2025-02-01Z', '{"color":"green", "stock":10, "info":{"active":false}}'),
        (3, '00000000-0000-0000-0000-000000000003', 'Banana',    30.00, 3.5, TRUE,  'Archived', 2, '2', 3, '2025-03-01Z', '{"color":"yellow","stock":15, "info":{"active":true}}'),
        (4, '00000000-0000-0000-0000-000000000004', 'a_b',       40.00, 4.5, FALSE, 'Archived', 2, '2', 4, '2025-04-01Z', '{"color":"red",   "stock":20, "info":{"active":false}}'),
        (5, '00000000-0000-0000-0000-000000000005', 'axb',       50.00, 5.5, TRUE,  'Draft',    0, '0', 0, '2025-05-01Z', '{"color":"blue",  "stock":25, "info":{"active":true}}'),
        (6, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL);
        """;

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var connection = Connect();
        await connection.ExecuteAsync(Seed);
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public static FlectoBuilder Query() => new(Table, DialectType.Postgres);

    /// <summary>Runs the query and returns ids in the order the database produced them.</summary>
    public async Task<int[]> OrderedIds(FlectoBuilder builder)
    {
        var (sql, parameters) = builder
            .Select(new FromTable(Table, [new Field("id")]))
            .Build();

        await using var connection = Connect();
        return [.. await connection.QueryAsync<int>(sql, parameters)];
    }

    /// <summary>Runs the query and returns ids sorted, for tests where row order is irrelevant.</summary>
    public async Task<int[]> Ids(FlectoBuilder builder)
    => [.. (await OrderedIds(builder)).Order()];

    public static async Task AssertIds(int[] expected, Task<int[]> actual)
    => Assert.Equal(expected, await actual);

    /// <summary>Runs a query that already has <see cref="FlectoBuilder.SelectCount"/> applied and returns its result.</summary>
    public async Task<int> ExecuteCount(FlectoBuilder countQuery)
    {
        var (sql, parameters) = countQuery.Build();

        await using var connection = Connect();
        return await connection.QuerySingleAsync<int>(sql, parameters);
    }

    private NpgsqlConnection Connect() => new(_container.GetConnectionString());
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
