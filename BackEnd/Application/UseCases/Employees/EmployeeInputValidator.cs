using Domain.Entities.Employees;
using FluentValidation;
using FluentValidation.Results;

namespace Application.UseCases.Employees;

public sealed class EmployeeInputValidator : AbstractValidator<EmployeeInput>
{
    public EmployeeInputValidator(TimeProvider timeProvider)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        var name = EmployeeErrors.InvalidText("fullName", 100);
        RuleFor(input => input.FullName).NotEmpty().WithMessage(name.Description).WithErrorCode(name.Code)
            .Must(value => value!.Trim().Length <= 100).WithMessage(name.Description).WithErrorCode(name.Code).OverridePropertyName("fullName");
        var email = EmployeeErrors.InvalidText("email", 256);
        RuleFor(input => input.Email).NotEmpty().WithMessage(email.Description).WithErrorCode(email.Code)
            .Must(value => value!.Trim().Length <= 256).WithMessage(email.Description).WithErrorCode(email.Code).OverridePropertyName("email");
        RuleFor(input => input.Email).Must(EmployeeValidation.IsEmail)
            .WithMessage(EmployeeErrors.EmailInvalid.Description).WithErrorCode(EmployeeErrors.EmailInvalid.Code)
            .When(input => !string.IsNullOrEmpty(input.Email?.Trim())).OverridePropertyName("email");
        var job = EmployeeErrors.InvalidText("jobTitle", 100);
        RuleFor(input => input.JobTitle).NotEmpty().WithMessage(job.Description).WithErrorCode(job.Code)
            .Must(value => value!.Trim().Length <= 100).WithMessage(job.Description).WithErrorCode(job.Code).OverridePropertyName("jobTitle");
        RuleFor(input => input.DepartmentId).NotEmpty()
            .WithMessage(EmployeeErrors.DepartmentRequired.Description).WithErrorCode(EmployeeErrors.DepartmentRequired.Code).OverridePropertyName("departmentId");
        RuleFor(input => input.HireDate).NotEmpty()
            .WithMessage(EmployeeErrors.HireDateInvalid.Description).WithErrorCode(EmployeeErrors.HireDateInvalid.Code)
            .Must(date => date <= DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            .WithMessage(EmployeeErrors.HireDateInvalid.Description).WithErrorCode(EmployeeErrors.HireDateInvalid.Code).OverridePropertyName("hireDate");
        RuleFor(input => input.BaseMonthlySalary).GreaterThan(0m)
            .WithMessage(EmployeeErrors.SalaryInvalid.Description).WithErrorCode(EmployeeErrors.SalaryInvalid.Code)
            .Must(EmployeeValidation.IsMoney).WithMessage(EmployeeErrors.SalaryInvalid.Description).WithErrorCode(EmployeeErrors.SalaryInvalid.Code).OverridePropertyName("baseMonthlySalary");
        RuleFor(input => input.Status).IsInEnum().WithMessage(EmployeeErrors.StatusInvalid.Description)
            .WithErrorCode(EmployeeErrors.StatusInvalid.Code).OverridePropertyName("status");
        RuleFor(input => input.PayComponents).NotNull().WithMessage(EmployeeErrors.ItemsRequired.Description)
            .WithErrorCode(EmployeeErrors.ItemsRequired.Code).OverridePropertyName("payComponents");
        RuleForEach(input => input.PayComponents).NotNull().WithMessage(EmployeeErrors.ItemRequired.Description)
            .WithErrorCode(EmployeeErrors.ItemRequired.Code).SetValidator(new EmployeePayComponentInputValidator()).OverridePropertyName("payComponents");
        RuleFor(input => input.PayComponents).Custom((items, context) =>
        {
            if (items is null) return;
            HashSet<Guid> seen = [];
            for (var index = 0; index < items.Count; index++)
                if (items[index] is { PayComponentTypeId: var id } && id != Guid.Empty && !seen.Add(id))
                    context.AddFailure(new ValidationFailure($"payComponents[{index}].payComponentTypeId", EmployeeErrors.DuplicateType.Description)
                    { ErrorCode = EmployeeErrors.DuplicateType.Code });
        });
    }
}
