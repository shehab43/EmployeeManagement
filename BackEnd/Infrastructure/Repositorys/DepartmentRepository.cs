using Domain.Abstractions.Contracts;
using Domain.Entities.Departments;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositorys;

public sealed class DepartmentRepository(ApplicationDbContext context) : GenericRepository<Department>(context), IDepartmentRepository
{
    public async Task<IReadOnlyList<Department>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        await GetAll().OrderBy(department => department.Name).ThenBy(department => department.Id).ToListAsync(cancellationToken);
}
