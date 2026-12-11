using Domain.Common;
using Application.Abstractions.Pageination;
using Application.Extensions;
using MediatR;
using Domain.Abstractions.Contracts;

namespace Application.UseCases.Employees.Queries.GetEmployees;

public sealed class GetEmployeesQueryHandler(IEmployeeRepository employees)
    : IRequestHandler<GetEmployeesQuery, Result<PageinatedList<EmployeeSummary>>>
{
    public async Task<Result<PageinatedList<EmployeeSummary>>> Handle(GetEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        var normalized = request.Search?.Trim().ToUpperInvariant();
        var query = employees.GetAll();
        if (!string.IsNullOrEmpty(normalized))
            query = query.Where(employee => employee.FullName.ToUpper().Contains(normalized));
        var source = query.OrderBy(employee => employee.Id).Project<EmployeeSummary>();
        return Result.Success(await PageinatedList<EmployeeSummary>.CreateAsync(
            source, request.PageSize, request.PageNumber, cancellationToken));
    }
}
