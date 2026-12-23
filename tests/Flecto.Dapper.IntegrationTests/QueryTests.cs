using Flecto.Core.Enums;
using Flecto.Core.Models.Filters;
using Flecto.Dapper.IntegrationTests.Fixtures;
using static Flecto.Dapper.IntegrationTests.Fixtures.PostgresFixture;

namespace Flecto.Dapper.IntegrationTests;

[Collection(PostgresCollection.Name)]
public class QueryTests(PostgresFixture db)
{
    private static NumericFilter<int> SortById(bool descending) =>
        new() { Sort = new Sort(1, descending) };

    [Fact]
    public async Task Sort_OrdersRows()
    {
        await AssertIds(
            [1, 2, 3, 4, 5, 6],
            db.OrderedIds(Query().BindNumeric(SortById(false), "id"))
        );
        await AssertIds(
            [6, 5, 4, 3, 2, 1],
            db.OrderedIds(Query().BindNumeric(SortById(true), "id"))
        );
    }

    [Fact]
    public async Task Sort_UsesPositionNotCallOrder()
    {
        var query = Query()
            .BindNumeric(
                new NumericFilter<int> { Sort = new Sort(2, true) },
                "id"
            )
            .BindNumeric(
                new NumericFilter<int>
                {
                    Sort = new Sort(1, false),
                    IsNull = false,
                },
                "status_value"
            );

        await AssertIds([5, 2, 1, 4, 3], db.OrderedIds(query));
    }

    [Fact]
    public async Task Paging_ReturnsRequestedPage()
    {
        Task<int[]> Page(int page) =>
            db.OrderedIds(
                Query()
                    .BindNumeric(SortById(false), "id")
                    .ApplyPaging(new() { Limit = 4, Page = page })
            );

        await AssertIds([1, 2, 3, 4], Page(1));
        await AssertIds([5, 6], Page(2));
        Assert.Empty(await Page(3));
    }

    [Fact]
    public async Task Count_AppliesFiltersAndIgnoresSort()
    {
        var query = Query()
            .BindBool(new() { Eq = true }, "is_active")
            .BindNumeric(SortById(true), "id")
            .SelectCount();

        Assert.Equal(3, await db.ExecuteCount(query));
    }

    [Fact]
    public async Task Clone_BeforeSelect_GivesCountAndPage()
    {
        var query = Query()
            .BindBool(new() { Eq = true }, "is_active")
            .BindNumeric(SortById(false), "id");

        Assert.Equal(3, await db.ExecuteCount(query.Clone().SelectCount()));
        await AssertIds(
            [1, 3],
            db.OrderedIds(query.ApplyPaging(new() { Limit = 2, Page = 1 }))
        );
    }

    [Fact]
    public async Task Clone_AfterSelectCount_AllowsNewSelect()
    {
        var count = Query()
            .BindBool(new() { Eq = true }, "is_active")
            .SelectCount();

        Assert.Equal(3, await db.ExecuteCount(count));
        await AssertIds([1, 3, 5], db.Ids(count.Clone()));
    }

    [Fact]
    public void Clone_OfCountQuery_StillForbidsPaging() =>
        Assert.Throws<ArgumentException>(() =>
            Query()
                .SelectCount()
                .Clone()
                .ApplyPaging(new() { Limit = 1, Page = 2 })
        );

    [Fact]
    public async Task Clone_OfPagedQuery_CountsAllRows()
    {
        var page = Query()
            .BindBool(new() { Eq = true }, "is_active")
            .BindNumeric(SortById(false), "id")
            .ApplyPaging(new() { Limit = 2, Page = 2 });

        Assert.Equal(3, await db.ExecuteCount(page.Clone().SelectCount()));
        await AssertIds([5], db.OrderedIds(page));
    }

    [KnownBugFact("fromTable is inserted into SQL as is")]
    public void Constructor_RejectsInjectionInTableName() =>
        Assert.Throws<ArgumentException>(() =>
            new FlectoBuilder(
                "products; DROP TABLE products --",
                DialectType.Postgres
            )
        );
}
