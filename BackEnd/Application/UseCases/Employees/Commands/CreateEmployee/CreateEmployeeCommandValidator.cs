using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using FluentValidation;

namespace Application.UseCases.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator(TimeProvider timeProvider, IEmployeeRepository employees,
        IDepartmentRepository departments, IPayComponentTypeRepository componentTypes)
    {
        RuleFor(request => request.Input).Cascade(CascadeMode.Stop).NotNull()
            .WithMessage(EmployeeErrors.InputRequired.Description).WithErrorCode(EmployeeErrors.InputRequired.Code)
            .SetValidator(new EmployeeInputValidator(timeProvider)).OverridePropertyName(string.Empty).DependentRules(() =>
            {
                RuleFor(request => request.Input.Email).MustAsync(async (email, token) => !await employees.ExistsByEmailAsync(email!, cancellationToken: token))
                    .WithMessage(EmployeeErrors.EmailNotUnique.Description).WithErrorCode(EmployeeErrors.EmailNotUnique.Code)
                    .WithState(_ => EmployeeErrors.EmailNotUnique).OverridePropertyName("email").DependentRules(() =>
                    {
                        RuleFor(request => request.Input).SetValidator(new EmployeeReferencesValidator(departments, componentTypes)).OverridePropertyName(string.Empty);
                    });
            });
    }
}
