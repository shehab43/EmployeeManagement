using Domain.Common;
using MediatR;
using Domain.Entities.Employees;

namespace Application.UseCases.Employees.Queries.GetEmployees;

public sealed record GetEmployeesQuery(int PageNumber = 1, int PageSize = 20, string? Search = null)
    : IRequest<Result<PageinatedList<EmployeeSummary>>>;
