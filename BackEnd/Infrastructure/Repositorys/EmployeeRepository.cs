using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositorys;

public sealed class EmployeeRepository(ApplicationDbContext context) : GenericRepository<Employee>(context), IEmployeeRepository
{
    public Task<bool> ExistsByEmailAsync(string email, Guid? excludingEmployeeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return AnyAsync(employee => employee.Id != excludingEmployeeId
            && employee.Email.ToUpper() == normalized, cancellationToken);
    }

    public Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return GetAll(employee => employee.Email.ToUpper() == normalized).SingleOrDefaultAsync(cancellationToken);
    }

    public Task<Employee?> GetWithItemsForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAll().AsTracking()
            .Include(employee => employee.Department)
            .Include(employee => employee.PayComponents).ThenInclude(item => item.PayComponentType)
            .AsSplitQuery().SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public override Task<Employee?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAll().AsTracking().Include(employee => employee.PayComponents)
            .SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAll()
            .Include(employee => employee.Department)
            .Include(employee => employee.PayComponents).ThenInclude(item => item.PayComponentType)
            .AsSplitQuery().SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);
}
