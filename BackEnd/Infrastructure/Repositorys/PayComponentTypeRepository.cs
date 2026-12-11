using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositorys;

public sealed class PayComponentTypeRepository(ApplicationDbContext context) : GenericRepository<PayComponentType>(context), IPayComponentTypeRepository
{
    private IQueryable<PayComponentType> AvailableTypes() => GetAll().Where(type =>
        type.Name.Trim().ToUpper() != "INCOME TAX" && type.Name.Trim().ToUpper() != "SOCIAL INSURANCE");

    public async Task<IReadOnlyList<PayComponentType>> GetAvailableByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var typeIds = ids.Distinct().ToArray();
        return await AvailableTypes().Where(type => typeIds.Contains(type.Id)).ToListAsync(cancellationToken);
    }

}
