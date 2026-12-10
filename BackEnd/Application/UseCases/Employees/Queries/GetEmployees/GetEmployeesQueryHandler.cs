using Application.Abstractions.Pageination;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Queries.GetEmployees;

public sealed class GetEmployeesQueryHandler(IPaginationService pagination)
    : IRequestHandler<GetEmployeesQuery, Result<PageinatedList<EmployeeSummary>>>
{
    public async Task<Result<PageinatedList<EmployeeSummary>>> Handle(GetEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        var search = request.Search?.Trim().ToUpperInvariant();
        return await pagination.CreateAsync<Employee, EmployeeSummary>(
            employee => new EmployeeSummary(employee.Id, employee.FullName, employee.Email,
                employee.JobTitle, employee.DepartmentId, employee.Department.Name, employee.HireDate, employee.BaseMonthlySalary,
                employee.Status.ToString()),
            request.PageSize, request.PageNumber,
            string.IsNullOrEmpty(search) ? null : employee => employee.FullName.ToUpper().Contains(search),
            cancellationToken);
    }
}
