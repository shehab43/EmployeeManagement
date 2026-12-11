using Domain.Entities.Employees;
using Domain.Common;

namespace Domain.Abstractions.Contracts;

public interface IEmployeeRepository : IGenericRepository<Employee>
{
    Task<bool> ExistsByEmailAsync(string email, Guid? excludingEmployeeId = null, CancellationToken cancellationToken = default);
    Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<PageinatedList<EmployeeSummary>> GetPageAsync(int pageNumber, int pageSize, string? search, CancellationToken cancellationToken = default);
    Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Employee?> GetWithItemsForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
}
