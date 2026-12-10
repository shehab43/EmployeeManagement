using Domain.Entities.Employees;

namespace Domain.Abstractions.Contracts;

public interface IEmployeeRepository : IGenericRepository<Employee>
{
    Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Employee?> GetWithItemsForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
}
