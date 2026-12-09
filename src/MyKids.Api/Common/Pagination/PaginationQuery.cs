namespace MyKids.Api.Common.Pagination;

public class PaginationQuery
{
    public const int MaxPageSize = 100;

    /// <summary>Page number, starting at 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Items per page (1 to 100).</summary>
    public int PageSize { get; init; } = 20;
}
