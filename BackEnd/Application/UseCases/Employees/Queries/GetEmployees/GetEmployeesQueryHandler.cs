using Domain.Common;
using Domain.Entities.Employees;
using MediatR;
using Domain.Abstractions.Contracts;

namespace Application.UseCases.Employees.Queries.GetEmployees;

public sealed class GetEmployeesQueryHandler(IEmployeeRepository employees)
    : IRequestHandler<GetEmployeesQuery, Result<PageinatedList<EmployeeSummary>>>
{
    public async Task<Result<PageinatedList<EmployeeSummary>>> Handle(GetEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        return await employees.GetPageAsync(request.PageNumber, request.PageSize, request.Search, cancellationToken);
    }
}
