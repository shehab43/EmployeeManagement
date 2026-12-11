using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using FluentValidation;
using FluentValidation.Results;

namespace Application.UseCases.Employees;

public sealed class EmployeeReferencesValidator : AbstractValidator<EmployeeInput>
{
    public EmployeeReferencesValidator(IDepartmentRepository departments, IPayComponentTypeRepository componentTypes)
    {
        RuleFor(input => input.DepartmentId).MustAsync(departments.DoesEntityExistAsync)
            .WithMessage(EmployeeErrors.DepartmentUnavailable.Description).WithErrorCode(EmployeeErrors.DepartmentUnavailable.Code)
            .OverridePropertyName("departmentId").DependentRules(() =>
            {
                RuleFor(input => input.PayComponents).CustomAsync(async (items, context, token) =>
                {
                    if (items is null || items.Count == 0) return;
                    var types = await componentTypes.GetAvailableByIdsAsync(items.Select(item => item.PayComponentTypeId), token);
                    for (var index = 0; index < items.Count; index++)
                        if (!types.Any(type => type.Id == items[index].PayComponentTypeId))
                            context.AddFailure(new ValidationFailure($"payComponents[{index}].payComponentTypeId", EmployeeErrors.TypeUnavailable.Description)
                            { ErrorCode = EmployeeErrors.TypeUnavailable.Code });
                });
            });
    }
}
