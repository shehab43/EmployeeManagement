using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositorys;

public sealed class EmployeeRepository : GenericRepository<Employee>, IEmployeeRepository
{
    private readonly ApplicationDbContext context;
    public EmployeeRepository(ApplicationDbContext context) : base(context) => this.context = context;
    public Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Employees.AsNoTracking()
            .Include(employee => employee.Allowances).ThenInclude(item => item.AllowanceType)
            .Include(employee => employee.Deductions).ThenInclude(item => item.DeductionType)
            .AsSplitQuery().SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);
}
