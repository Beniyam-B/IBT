namespace AddisEats.Api.DTOs;

/// <summary>The envelope every list endpoint returns.</summary>
/// <typeparam name="T">The kind of item in the list.</typeparam>
public class PagedResponse<T>
{
    public PagedResponse(IReadOnlyList<T> data, int page, int pageSize, int total)
    {
        Data = data;
        Page = page;
        PageSize = pageSize;
        Total = total;
    }

    /// <summary>The items on this page. Empty when nothing matches.</summary>
    public IReadOnlyList<T> Data { get; }

    /// <summary>The page number, starting at 1.</summary>
    /// <example>1</example>
    public int Page { get; }

    /// <summary>How many items fit on a page.</summary>
    /// <example>20</example>
    public int PageSize { get; }

    /// <summary>How many items match in all, across every page.</summary>
    /// <example>32</example>
    public int Total { get; }
}
