using ThulirPark.Api.Common;

namespace ThulirPark.Api.Tests;

public class PagingTests
{
    [Theory]
    [InlineData(null, null, 1, 20)]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-5, 500, 1, 100)]
    [InlineData(3, 10, 3, 10)]
    public void PageRequest_clamps_values(int? page, int? size, int expectedPage, int expectedSize)
    {
        var req = PageRequest.From(page, size);
        Assert.Equal(expectedPage, req.Page);
        Assert.Equal(expectedSize, req.PageSize);
    }

    [Fact]
    public void ToPage_returns_slice_and_totals()
    {
        var result = Enumerable.Range(1, 45).ToPage(new PageRequest(3, 20));
        Assert.Equal([41, 42, 43, 44, 45], result.Items);
        Assert.Equal(45, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.False(result.HasNext);
        Assert.True(result.HasPrevious);
    }

    [Fact]
    public void Empty_source_has_zero_pages()
    {
        var result = Array.Empty<int>().ToPage(new PageRequest());
        Assert.Equal(0, result.TotalPages);
        Assert.False(result.HasNext);
    }
}
