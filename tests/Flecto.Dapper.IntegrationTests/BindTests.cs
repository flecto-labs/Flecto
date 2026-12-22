using Flecto.Core.Models.Filters;
using Flecto.Core.Models.Filters.Enums;
using Flecto.Dapper.IntegrationTests.Fixtures;
using static Flecto.Dapper.IntegrationTests.Fixtures.PostgresFixture;

namespace Flecto.Dapper.IntegrationTests;

[Collection(PostgresCollection.Name)]
public class BindTests(PostgresFixture db)
{
    private enum Status
    {
        Draft = 0,
        Active = 1,
        Archived = 2,
    }

    [Flags]
    private enum Access
    {
        None = 0,
        Read = 1,
        Write = 2,
        Admin = 4,
    }

    private static DateTime Month(int month) =>
        new(2025, month, 1, 0, 0, 0, DateTimeKind.Utc);

    private static Guid Id(int n) =>
        Guid.Parse($"00000000-0000-0000-0000-{n:D12}");

    #region Numeric

    private Task<int[]> Price(NumericFilter<decimal> f) =>
        db.Ids(Query().BindNumeric(f, "price"));

    [Fact]
    public async Task Numeric_Comparisons()
    {
        await AssertIds([1], Price(new() { Eq = 10.50m }));
        await AssertIds([2, 3, 4, 5], Price(new() { NotEq = 10.50m }));
        await AssertIds([4, 5], Price(new() { Gt = 30m }));
        await AssertIds([3, 4, 5], Price(new() { Gte = 30m }));
        await AssertIds([1, 2], Price(new() { Lt = 30m }));
        await AssertIds([1, 2, 3], Price(new() { Lte = 30m }));
        await AssertIds([2, 3], Price(new() { Gt = 10.50m, Lt = 40m }));
    }

    [Fact]
    public async Task Numeric_In() =>
        await AssertIds([2, 4], Price(new() { In = [20m, 40m] }));

    [Fact]
    public async Task Numeric_NotIn_SingleValue() =>
        await AssertIds([1, 3, 4, 5], Price(new() { NotIn = [20m] }));

    [Fact]
    public async Task Numeric_NotIn_SeveralValues() =>
        await AssertIds([1, 3, 5], Price(new() { NotIn = [20m, 40m] }));

    [Fact]
    public async Task Numeric_IsNull()
    {
        await AssertIds([6], Price(new() { IsNull = true }));
        await AssertIds([1, 2, 3, 4, 5], Price(new() { IsNull = false }));
    }

    [Fact]
    public async Task Numeric_OtherClrTypes()
    {
        await AssertIds(
            [2],
            db.Ids(Query().BindNumeric(new NumericFilter<int> { Eq = 2 }, "id"))
        );
        await AssertIds(
            [2],
            db.Ids(
                Query().BindNumeric(new NumericFilter<short> { In = [2] }, "id")
            )
        );
        await AssertIds(
            [2],
            db.Ids(
                Query().BindNumeric(new NumericFilter<long> { In = [2] }, "id")
            )
        );
        await AssertIds(
            [4, 5],
            db.Ids(
                Query()
                    .BindNumeric(
                        new NumericFilter<double> { Gt = 3.5 },
                        "weight"
                    )
            )
        );
        await AssertIds(
            [4, 5],
            db.Ids(
                Query()
                    .BindNumeric(
                        new NumericFilter<float> { Gt = 3.5f },
                        "weight"
                    )
            )
        );
    }

    #endregion

    #region Date

    private Task<int[]> CreatedAt(DateFilter f) =>
        db.Ids(Query().BindDate(f, "created_at"));

    [Fact]
    public async Task Date_Comparisons()
    {
        await AssertIds([3], CreatedAt(new() { Eq = Month(3) }));
        await AssertIds([1, 2, 4, 5], CreatedAt(new() { NotEq = Month(3) }));
        await AssertIds(
            [2, 3],
            CreatedAt(new() { Gte = Month(2), Lt = Month(4) })
        );
        await AssertIds(
            [3, 4],
            CreatedAt(new() { Gt = Month(2), Lte = Month(4) })
        );
        await AssertIds([6], CreatedAt(new() { IsNull = true }));
    }

    [Fact]
    public async Task Date_In() =>
        await AssertIds([1, 5], CreatedAt(new() { In = [Month(1), Month(5)] }));

    [Fact]
    public async Task Date_NotIn_SeveralValues() =>
        await AssertIds(
            [2, 3, 4],
            CreatedAt(new() { NotIn = [Month(1), Month(5)] })
        );

    #endregion

    #region Guid

    private Task<int[]> ByGuid(GuidFilter f) =>
        db.Ids(Query().BindGuid(f, "guid"));

    [Fact]
    public async Task Guid_Comparisons()
    {
        await AssertIds([2], ByGuid(new() { Eq = Id(2) }));
        await AssertIds([1, 3, 4, 5], ByGuid(new() { NotEq = Id(2) }));
        await AssertIds([1, 2], ByGuid(new() { In = [Id(1), Id(2)] }));
        await AssertIds([6], ByGuid(new() { IsNull = true }));
    }

    [Fact]
    public async Task Guid_NotIn_SeveralValues() =>
        await AssertIds([3, 4, 5], ByGuid(new() { NotIn = [Id(1), Id(2)] }));

    #endregion

    #region Bool

    [Fact]
    public async Task Bool_Comparisons()
    {
        Task<int[]> Run(BoolFilter f) =>
            db.Ids(Query().BindBool(f, "is_active"));

        await AssertIds([1, 3, 5], Run(new() { Eq = true }));
        await AssertIds([2, 4], Run(new() { NotEq = true }));
        await AssertIds([6], Run(new() { IsNull = true }));
    }

    #endregion

    #region Enum

    private Task<int[]> ByStatus(EnumFilter<Status> f, EnumFilterMode mode)
    {
        var column = mode switch
        {
            EnumFilterMode.Name => "status_name",
            EnumFilterMode.Value => "status_value",
            _ => "status_vstr",
        };
        return db.Ids(Query().BindEnum(f, column, mode));
    }

    [Theory]
    [InlineData(EnumFilterMode.Name)]
    [InlineData(EnumFilterMode.Value)]
    [InlineData(EnumFilterMode.ValueString)]
    public async Task Enum_Comparisons(EnumFilterMode mode)
    {
        await AssertIds([1, 2], ByStatus(new() { Eq = Status.Active }, mode));
        await AssertIds(
            [3, 4, 5],
            ByStatus(new() { NotEq = Status.Active }, mode)
        );
        await AssertIds([6], ByStatus(new() { IsNull = true }, mode));
    }

    [Theory]
    [InlineData(EnumFilterMode.Name)]
    [InlineData(EnumFilterMode.Value)]
    [InlineData(EnumFilterMode.ValueString)]
    public async Task Enum_In_And_NotIn(EnumFilterMode mode)
    {
        Status[] statuses = [Status.Active, Status.Draft];

        await AssertIds([1, 2, 5], ByStatus(new() { In = statuses }, mode));
        await AssertIds([3, 4], ByStatus(new() { NotIn = statuses }, mode));
    }

    [Fact]
    public async Task FlagsEnum_Comparisons()
    {
        Task<int[]> Run(FlagsEnumFilter<Access> f) =>
            db.Ids(Query().BindFlagsEnum(f, "flags"));

        await AssertIds([3], Run(new() { Eq = Access.Read | Access.Write }));
        await AssertIds(
            [1, 2, 4, 5],
            Run(new() { NotEq = Access.Read | Access.Write })
        );
        await AssertIds([1, 3], Run(new() { HasFlag = Access.Read }));
        await AssertIds([2, 4, 5], Run(new() { NotHasFlag = Access.Read }));
        await AssertIds([6], Run(new() { IsNull = true }));
    }

    #endregion

    #region String

    private Task<int[]> Name(StringFilter f) =>
        db.Ids(Query().BindString(f, "name"));

    [Fact]
    public async Task String_CaseSensitive()
    {
        await AssertIds([1], Name(new() { Eq = "Apple" }));
        Assert.Empty(await Name(new() { Eq = "APPLE" }));
        await AssertIds([2, 3, 4, 5], Name(new() { NotEq = "Apple" }));
        await AssertIds([1, 3], Name(new() { In = ["Apple", "Banana"] }));
        await AssertIds([2, 4, 5], Name(new() { NotIn = ["Apple", "Banana"] }));
        await AssertIds([1, 2], Name(new() { Contains = "ppl" }));
        await AssertIds([1], Name(new() { StartsWith = "App" }));
        await AssertIds([2], Name(new() { EndsWith = "pie" }));
        await AssertIds([6], Name(new() { IsNull = true }));
    }

    [Fact]
    public async Task String_CaseInsensitive()
    {
        await AssertIds(
            [1],
            Name(new() { CaseSensitive = false, Eq = "APPLE" })
        );
        await AssertIds(
            [2, 3, 4, 5],
            Name(new() { CaseSensitive = false, NotEq = "APPLE" })
        );
        await AssertIds(
            [1, 3],
            Name(new() { CaseSensitive = false, In = ["APPLE", "BANANA"] })
        );
        await AssertIds(
            [2, 4, 5],
            Name(new() { CaseSensitive = false, NotIn = ["APPLE", "BANANA"] })
        );
        await AssertIds(
            [1, 2],
            Name(new() { CaseSensitive = false, StartsWith = "APP" })
        );
    }

    [KnownBugFact("'_' and '%' are not escaped in ILIKE")]
    public async Task String_CaseInsensitiveEq_TreatsWildcardsLiterally() =>
        await AssertIds([4], Name(new() { CaseSensitive = false, Eq = "A_B" }));

    [KnownBugFact("'_' and '%' are not escaped in LIKE")]
    public async Task String_Match_TreatsWildcardsLiterally()
    {
        await AssertIds([4], Name(new() { Contains = "a_b" }));
        await AssertIds([4], Name(new() { StartsWith = "a_" }));
        await AssertIds([4], Name(new() { EndsWith = "_b" }));
        Assert.Empty(await Name(new() { Contains = "%" }));
    }

    #endregion

    #region Json

    [Fact]
    public async Task Json_Paths()
    {
        await AssertIds(
            [1, 4],
            db.Ids(Query().BindString(new() { Eq = "red" }, "data->>'color'"))
        );
        await AssertIds(
            [3, 4, 5],
            db.Ids(
                Query()
                    .BindNumeric(
                        new NumericFilter<int> { Gt = 10 },
                        "data->>'stock'"
                    )
            )
        );
        await AssertIds(
            [1, 3, 5],
            db.Ids(
                Query().BindBool(new() { Eq = true }, "data->'info'->>'active'")
            )
        );
    }

    #endregion

    [Fact]
    public async Task SeveralFilters_AreCombinedWithAnd()
    {
        var query = Query()
            .BindBool(new() { Eq = true }, "is_active")
            .BindNumeric(new NumericFilter<decimal> { Gte = 30m }, "price")
            .BindString(new() { NotEq = "Banana" }, "name");

        await AssertIds([5], db.Ids(query));
    }

    [Fact]
    public async Task NullFilters_DoNotRestrictResult() =>
        await AssertIds(
            [1, 2, 3, 4, 5, 6],
            db.Ids(
                Query().BindString(null, "name").BindDate(null, "created_at")
            )
        );
}
