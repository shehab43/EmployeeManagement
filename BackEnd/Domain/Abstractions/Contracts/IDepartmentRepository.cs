using Domain.Entities.Departments;

namespace Domain.Abstractions.Contracts;

public interface IDepartmentRepository : IGenericRepository<Department>
{
    Task<IReadOnlyList<Department>> GetCatalogAsync(CancellationToken cancellationToken = default);
}
