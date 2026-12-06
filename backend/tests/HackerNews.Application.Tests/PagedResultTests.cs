using HackerNews.Application.Common;

namespace HackerNews.Application.Tests;

public class PagedResultTests
{
    private static readonly IReadOnlyList<int> FortyFive = Enumerable.Range(1, 45).ToList();

    [Fact]
    public void Create_FirstPage_ReturnsFirstSliceAndTotals()
    {
        var result = PagedResult.Create(FortyFive, page: 1, pageSize: 20, map: x => x);

        result.Items.Should().Equal(Enumerable.Range(1, 20));
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.TotalCount.Should().Be(45);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public void Create_LastPartialPage_ReturnsRemainder()
    {
        var result = PagedResult.Create(FortyFive, page: 3, pageSize: 20, map: x => x);

        result.Items.Should().Equal(41, 42, 43, 44, 45);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public void Create_ExactMultiple_HasNoExtraPage()
    {
        var result = PagedResult.Create(Enumerable.Range(1, 40).ToList(), page: 2, pageSize: 20, map: x => x);

        result.Items.Should().HaveCount(20);
        result.TotalPages.Should().Be(2);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(10_000)]
    [InlineData(int.MaxValue)] // (page - 1) * pageSize would overflow int
    public void Create_PagePastTheEnd_ReturnsEmptyItemsWithCorrectTotals(int page)
    {
        var result = PagedResult.Create(FortyFive, page, pageSize: 20, map: x => x);

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(45);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public void Create_EmptySource_HasZeroPages()
    {
        var result = PagedResult.Create(Array.Empty<int>(), page: 1, pageSize: 20, map: x => x);

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    [Fact]
    public void Create_MapsOnlyItemsOnTheRequestedPage()
    {
        var mapped = new List<int>();

        PagedResult.Create(FortyFive, page: 2, pageSize: 10, map: x => { mapped.Add(x); return x; });

        mapped.Should().Equal(Enumerable.Range(11, 10));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    public void Create_InvalidPageOrSize_Throws(int page, int pageSize)
    {
        var act = () => PagedResult.Create(FortyFive, page, pageSize, x => x);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
