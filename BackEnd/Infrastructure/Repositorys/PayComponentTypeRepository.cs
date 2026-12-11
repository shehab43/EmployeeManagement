using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositorys;

public sealed class PayComponentTypeRepository(ApplicationDbContext context) : GenericRepository<PayComponentType>(context), IPayComponentTypeRepository
{
    private IQueryable<PayComponentType> AvailableTypes() => GetAll().Where(type =>
        type.Name.Trim().ToUpper() != "INCOME TAX" && type.Name.Trim().ToUpper() != "SOCIAL INSURANCE");

    public Task<IReadOnlyList<PayComponentType>> GetAvailableByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var typeIds = ids.Distinct().ToArray();
        return ReadAsync(AvailableTypes().Where(type => typeIds.Contains(type.Id)), cancellationToken);
    }

    public Task<IReadOnlyList<PayComponentType>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        ReadAsync(AvailableTypes().OrderBy(type => type.Kind).ThenBy(type => type.Name).ThenBy(type => type.Id), cancellationToken);

    private static async Task<IReadOnlyList<PayComponentType>> ReadAsync(IQueryable<PayComponentType> query, CancellationToken cancellationToken) =>
        await query.ToListAsync(cancellationToken);
}
