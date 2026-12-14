namespace ThulirPark.Api.Common;

/// <summary>Query-string paging. Page is 1-based; page size is clamped to 1..100.</summary>
public sealed record PageRequest(int Page = 1, int PageSize = 20)
{
    public const int MaxPageSize = 100;

    public static PageRequest From(int? page, int? pageSize) =>
        new(Math.Max(1, page ?? 1), Math.Clamp(pageSize ?? 20, 1, MaxPageSize));

    public int Skip => (Page - 1) * PageSize;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;

    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) => new(Items.Select(map).ToList(), Page, PageSize, TotalCount);
}

public static class PagingExtensions
{
    public static PagedResult<T> ToPage<T>(this IEnumerable<T> source, PageRequest request)
    {
        var list = source as IReadOnlyCollection<T> ?? source.ToList();
        return new PagedResult<T>(list.Skip(request.Skip).Take(request.PageSize).ToList(), request.Page, request.PageSize, list.Count);
    }
}
