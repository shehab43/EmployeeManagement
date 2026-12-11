using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;
using Application.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Application.UseCases.Employees.Queries.GetPayComponentTypes;

public sealed record PayComponentTypeDetail(Guid Id, string Name, string Kind);
public sealed record GetPayComponentTypesQuery : IRequest<Result<IReadOnlyList<PayComponentTypeDetail>>>;

public sealed class GetPayComponentTypesQueryHandler(IPayComponentTypeRepository types)
    : IRequestHandler<GetPayComponentTypesQuery, Result<IReadOnlyList<PayComponentTypeDetail>>>
{
    public async Task<Result<IReadOnlyList<PayComponentTypeDetail>>> Handle(GetPayComponentTypesQuery request, CancellationToken cancellationToken) =>
        Result.Success<IReadOnlyList<PayComponentTypeDetail>>(await types.GetAll(type =>
                type.Name.Trim().ToUpper() != "INCOME TAX" && type.Name.Trim().ToUpper() != "SOCIAL INSURANCE")
            .OrderBy(type => type.Kind).ThenBy(type => type.Name).ThenBy(type => type.Id)
            .Project<PayComponentTypeDetail>().ToListAsync(cancellationToken));
}
