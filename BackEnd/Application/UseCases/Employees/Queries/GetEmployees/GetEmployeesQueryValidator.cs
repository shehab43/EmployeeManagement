using Domain.Entities.Employees;
using FluentValidation;

namespace Application.UseCases.Employees.Queries.GetEmployees;

public sealed class GetEmployeesQueryValidator : AbstractValidator<GetEmployeesQuery>
{
    public GetEmployeesQueryValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(1)
            .WithMessage(EmployeeErrors.PageNumber.Description).WithErrorCode(EmployeeErrors.PageNumber.Code).OverridePropertyName("pageNumber");
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100)
            .WithMessage(EmployeeErrors.PageSize.Description).WithErrorCode(EmployeeErrors.PageSize.Code).OverridePropertyName("pageSize");
        RuleFor(query => query.PageNumber).Must((query, page) => query.PageSize <= 0 || page < 1
            || ((long)page - 1) * query.PageSize <= int.MaxValue)
            .WithMessage(EmployeeErrors.PagingOffset.Description).WithErrorCode(EmployeeErrors.PagingOffset.Code).OverridePropertyName("pageNumber");
    }
}
