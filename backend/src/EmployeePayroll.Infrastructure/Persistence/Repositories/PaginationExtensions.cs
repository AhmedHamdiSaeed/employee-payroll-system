using EmployeePayroll.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace EmployeePayroll.Infrastructure.Persistence.Repositories;

internal static class PaginationExtensions
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 200;

    public static (int PageNumber, int PageSize) Normalize(int pageNumber, int pageSize) =>
        (Math.Max(1, pageNumber), Math.Clamp(pageSize <= 0 ? DefaultPageSize : pageSize, 1, MaxPageSize));

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBySql,
        Func<IEnumerable<T>, IEnumerable<T>>? sqliteOrderBy,
        bool isSqlServer,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var (page, size) = Normalize(pageNumber, pageSize);
        var totalCount = await query.CountAsync(cancellationToken);

        List<T> items;
        if (isSqlServer || sqliteOrderBy is null)
        {
            items = await orderBySql(query)
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync(cancellationToken);
        }
        else
        {
            // SQLite EF Core cannot translate DateTimeOffset ORDER BY clauses; project via memory-ordered list for test parity.
            var all = await query.ToListAsync(cancellationToken);
            items = sqliteOrderBy(all)
                .Skip((page - 1) * size)
                .Take(size)
                .ToList();
        }

        return new PagedResult<T>(items, page, size, totalCount);
    }
}

