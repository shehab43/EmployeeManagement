using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Domain.Common;
using Application.Abstractions.Pageination;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositorys;

public sealed class EmployeeRepository : GenericRepository<Employee>, IEmployeeRepository
{
    private readonly ApplicationDbContext context;
    private readonly IPaginationService pagination;
    public EmployeeRepository(ApplicationDbContext context, IPaginationService pagination) : base(context)
    {
        this.context = context;
        this.pagination = pagination;
    }
    public Task<bool> ExistsByEmailAsync(string email, Guid? excludingEmployeeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return context.Employees.AsNoTracking().AnyAsync(employee => employee.Id != excludingEmployeeId
            && employee.Email.ToUpper() == normalized, cancellationToken);
    }

    public Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return context.Employees.AsNoTracking().SingleOrDefaultAsync(employee => employee.Email.ToUpper() == normalized, cancellationToken);
    }

    public Task<PageinatedList<EmployeeSummary>> GetPageAsync(int pageNumber, int pageSize, string? search, CancellationToken cancellationToken = default)
    {
        var normalized = search?.Trim().ToUpperInvariant();
        return pagination.CreateAsync<Employee, EmployeeSummary>(
            employee => new EmployeeSummary(employee.Id, employee.FullName, employee.Email, employee.JobTitle,
                employee.DepartmentId, employee.Department.Name, employee.HireDate, employee.BaseMonthlySalary, employee.Status.ToString()),
            pageSize, pageNumber, string.IsNullOrEmpty(normalized) ? null : employee => employee.FullName.ToUpper().Contains(normalized), cancellationToken);
    }

    public Task<Employee?> GetWithItemsForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Employees.AsTracking()
            .Include(employee => employee.Department)
            .Include(employee => employee.PayComponents).ThenInclude(item => item.PayComponentType)
            .AsSplitQuery().SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public override Task<Employee?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Employees.AsTracking().Include(employee => employee.PayComponents)
            .SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Employees.AsNoTracking()
            .Include(employee => employee.Department)
            .Include(employee => employee.PayComponents).ThenInclude(item => item.PayComponentType)
            .AsSplitQuery().SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);
}
