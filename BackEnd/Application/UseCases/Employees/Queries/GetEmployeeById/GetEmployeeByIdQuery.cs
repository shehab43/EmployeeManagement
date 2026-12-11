using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Queries.GetEmployeeById;

public sealed record GetEmployeeByIdQuery(Guid Id) : IRequest<Result<EmployeeDetail>>;

public sealed class GetEmployeeByIdQueryHandler(IEmployeeRepository employees)
    : IRequestHandler<GetEmployeeByIdQuery, Result<EmployeeDetail>>
{
    public async Task<Result<EmployeeDetail>> Handle(GetEmployeeByIdQuery request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetWithItemsAsync(request.Id, cancellationToken);
        return employee is null ? Result.Failure<EmployeeDetail>(EmployeeErrors.NotFound) : EmployeeDetail.From(employee);
    }
}
