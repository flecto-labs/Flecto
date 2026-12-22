using Flecto.Core.Models.Filters;
using Flecto.Core.Models.Filters.Enums;
using Flecto.Dapper.IntegrationTests.Fixtures;
using static Flecto.Dapper.IntegrationTests.Fixtures.PostgresFixture;

namespace Flecto.Dapper.IntegrationTests;

[Collection(PostgresCollection.Name)]
public class SearchTests(PostgresFixture db)
{
    [Fact]
    public async Task Search_LooksInAllColumns()
    => await AssertIds([1, 4], db.Ids(Query().Search(new() { Value = "RED" }, "name", "data->>'color'")));

    [Fact]
    public async Task Search_RespectsCaseSensitivity()
    {
        await AssertIds([1, 2], db.Ids(Query().Search(new() { Value = "apple" }, "name")));
        await AssertIds([2], db.Ids(Query().Search(new() { Value = "apple", CaseSensitive = true }, "name")));
    }

    [KnownBugFact("'_' and '%' are not escaped in Search")]
    public async Task Search_TreatsWildcardsLiterally()
    => await AssertIds([4], db.Ids(Query().Search(new() { Value = "a_b" }, "name")));

    [Fact]
    public async Task SearchTsVector_Plain()
    => await AssertIds([1, 2], db.Ids(Query().SearchTsVector(new() { Value = "apple" }, ["name"])));

    [Fact]
    public async Task SearchTsVector_WebStyle()
    => await AssertIds([1], db.Ids(Query().SearchTsVector(new() { Value = "apple -pie" }, ["name"], TextSearchMode.WebStyle)));

    [Fact]
    public async Task SearchTsVector_UsesConfig()
    => await AssertIds([1, 2], db.Ids(Query().SearchTsVector(new() { Value = "apples" }, ["name"], config: "english")));

    [KnownBugFact("tsvector config is inserted into SQL as is")]
    public async Task SearchTsVector_RejectsInjectionInConfig()
    => await Assert.ThrowsAnyAsync<Exception>(
        () => db.Ids(Query().SearchTsVector(new() { Value = "zzz" }, ["name"], config: "simple', 'x') IS NOT NULL --")));

    [Fact]
    public async Task Values_AreNotInterpretedAsSql()
    => Assert.Empty(await db.Ids(Query().Search(new() { Value = "' OR 1=1 --" }, "name")));
}
