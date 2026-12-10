using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositorys;

public sealed class EmployeeRepository : GenericRepository<Employee>, IEmployeeRepository
{
    private readonly ApplicationDbContext context;
    public EmployeeRepository(ApplicationDbContext context) : base(context) => this.context = context;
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
