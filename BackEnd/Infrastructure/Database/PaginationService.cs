using System.Linq.Expressions;
using Application.Abstractions.Pageination;
using Domain.Entities;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public sealed class PaginationService(ApplicationDbContext context) : IPaginationService
{
    public async Task<PageinatedList<T>> CreateAsync<TEntity, T>(
        Expression<Func<TEntity, T>> selector,
        int pageSize,
        int pageNumber,
        Expression<Func<TEntity, bool>>? filter = null,
        CancellationToken cancellationToken = default) where TEntity : BaseEntity
    {
        if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");
        if (pageNumber <= 0) throw new ArgumentOutOfRangeException(nameof(pageNumber), "Page number must be greater than zero.");

        var query = context.Set<TEntity>().AsNoTracking().AsQueryable();
        if (filter is not null) query = query.Where(filter);

        var count = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(entity => entity.Id)
            .Skip(checked((pageNumber - 1) * pageSize)).Take(pageSize)
            .Select(selector).ToListAsync(cancellationToken);
        return new PageinatedList<T>(items, pageNumber, pageSize, count);
    }
}
