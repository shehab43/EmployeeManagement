using Application.Abstractions.Pageination;
using Domain.Common;
using FluentValidation;
using MediatR;

namespace Application.UseCases.Employees.Queries.GetEmployees;

public sealed record GetEmployeesQuery(int PageNumber = 1, int PageSize = 20, string? Search = null)
    : IRequest<Result<PageinatedList<EmployeeSummary>>>;

public sealed record EmployeeSummary(Guid Id, string FullName, string Email, string JobTitle,
    Guid DepartmentId, string DepartmentName, DateOnly HireDate, decimal BaseMonthlySalary, string Status);

public sealed class GetEmployeesQueryValidator : AbstractValidator<GetEmployeesQuery>
{
    public GetEmployeesQueryValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(1)
            .WithErrorCode("Employees.PageNumber").OverridePropertyName("pageNumber");
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100)
            .WithErrorCode("Employees.PageSize").OverridePropertyName("pageSize");
        RuleFor(query => query.PageNumber)
            .Must((query, page) => query.PageSize <= 0 || page < 1
                || ((long)page - 1) * query.PageSize <= int.MaxValue)
            .WithMessage("The paging offset is too large.")
            .WithErrorCode("Employees.PagingOffset").OverridePropertyName("pageNumber");
    }
}
