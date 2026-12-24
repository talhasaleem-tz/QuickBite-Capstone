using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace QuickBite.Api.Common;

/// <summary>One page of results plus the totals the client needs to show paging controls.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

/// <summary>Query-string paging values shared by every list endpoint (?page=1&amp;pageSize=10).</summary>
public class PagingQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 10;
}

public static class PagingExtensions
{
    /// <summary>
    /// Runs two SQL queries: a COUNT for the totals and a SELECT ... OFFSET/LIMIT for the page.
    /// The query must already be sorted so pages are stable.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, int page, int pageSize, CancellationToken ct = default)
    {
        var totalCount = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResult<T>(items, page, pageSize, totalCount, totalPages);
    }
}
