using Domain.Entities.Employees;
using FluentValidation;

namespace Application.UseCases.Employees;

public sealed class EmployeePayComponentInputValidator : AbstractValidator<EmployeePayComponentInput>
{
    public EmployeePayComponentInputValidator()
    {
        RuleFor(item => item.PayComponentTypeId).NotEmpty().WithMessage(EmployeeErrors.TypeRequired.Description)
            .WithErrorCode(EmployeeErrors.TypeRequired.Code).OverridePropertyName("payComponentTypeId");
        RuleFor(item => item.Amount).Must(EmployeeValidation.IsMoney).WithMessage(EmployeeErrors.AmountInvalid.Description)
            .WithErrorCode(EmployeeErrors.AmountInvalid.Code).OverridePropertyName("amount");
    }
}
