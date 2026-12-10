using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Queries.GetItemTypes;

public sealed record ItemType(Guid Id, string Name);
public sealed record GetAllowanceTypesQuery : IRequest<Result<IReadOnlyList<ItemType>>>;
public sealed record GetDeductionTypesQuery : IRequest<Result<IReadOnlyList<ItemType>>>;

public sealed class GetAllowanceTypesQueryHandler(IGenericRepository<AllowanceType> types)
    : IRequestHandler<GetAllowanceTypesQuery, Result<IReadOnlyList<ItemType>>>
{
    public async Task<Result<IReadOnlyList<ItemType>>> Handle(GetAllowanceTypesQuery request, CancellationToken cancellationToken) =>
        Result.Success<IReadOnlyList<ItemType>>((await types.GetAllAsync(cancellationToken))
            .OrderBy(type => type.Name).ThenBy(type => type.Id).Select(type => new ItemType(type.Id, type.Name)).ToArray());
}

public sealed class GetDeductionTypesQueryHandler(IGenericRepository<DeductionType> types)
    : IRequestHandler<GetDeductionTypesQuery, Result<IReadOnlyList<ItemType>>>
{
    public async Task<Result<IReadOnlyList<ItemType>>> Handle(GetDeductionTypesQuery request, CancellationToken cancellationToken) =>
        Result.Success<IReadOnlyList<ItemType>>((await types.GetAllAsync(cancellationToken))
            .Where(type => !DeductionType.IsCalculated(type.Name))
            .OrderBy(type => type.Name).ThenBy(type => type.Id).Select(type => new ItemType(type.Id, type.Name)).ToArray());
}
