using Microsoft.EntityFrameworkCore;

namespace MyKids.Api.Common.Pagination;

public static class QueryableExtensions
{
    /// <summary>
    /// Runs a COUNT and a single page query. The source must already be ordered,
    /// otherwise pages are not stable.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> source,
        PaginationQuery query,
        CancellationToken cancellationToken)
    {
        var totalCount = await source.CountAsync(cancellationToken);

        var items = totalCount == 0
            ? []
            : await source
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, query.Page, query.PageSize, totalCount);
    }
}
