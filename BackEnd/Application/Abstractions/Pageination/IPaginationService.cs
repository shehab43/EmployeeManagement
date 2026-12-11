using System.Linq.Expressions;
using Domain.Entities;
using Domain.Common;

namespace Application.Abstractions.Pageination;

public interface IPaginationService
{
    Task<PageinatedList<T>> CreateAsync<TEntity, T>(
        Expression<Func<TEntity, T>> selector,
        int pageSize,
        int pageNumber,
        Expression<Func<TEntity, bool>>? filter = null,
        CancellationToken cancellationToken = default) where TEntity : BaseEntity;
}
