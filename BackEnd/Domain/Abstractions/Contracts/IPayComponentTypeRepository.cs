using Domain.Entities.Employees;

namespace Domain.Abstractions.Contracts;

public interface IPayComponentTypeRepository : IGenericRepository<PayComponentType>
{
    Task<IReadOnlyList<PayComponentType>> GetAvailableByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayComponentType>> GetCatalogAsync(CancellationToken cancellationToken = default);
}
