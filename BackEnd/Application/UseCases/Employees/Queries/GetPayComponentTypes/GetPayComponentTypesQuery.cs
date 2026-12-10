using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Queries.GetPayComponentTypes;

public sealed record PayComponentTypeDetail(Guid Id, string Name, string Kind);
public sealed record GetPayComponentTypesQuery : IRequest<Result<IReadOnlyList<PayComponentTypeDetail>>>;

public sealed class GetPayComponentTypesQueryHandler(IGenericRepository<PayComponentType> types)
    : IRequestHandler<GetPayComponentTypesQuery, Result<IReadOnlyList<PayComponentTypeDetail>>>
{
    public async Task<Result<IReadOnlyList<PayComponentTypeDetail>>> Handle(GetPayComponentTypesQuery request, CancellationToken cancellationToken) =>
        Result.Success<IReadOnlyList<PayComponentTypeDetail>>((await types.GetAllAsync(cancellationToken))
            .Where(type => !PayComponentType.IsCalculated(type.Name))
            .OrderBy(type => type.Kind).ThenBy(type => type.Name).ThenBy(type => type.Id)
            .Select(type => new PayComponentTypeDetail(type.Id, type.Name, type.Kind.ToString())).ToArray());
}
