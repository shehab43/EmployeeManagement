using Domain.Common;
using Domain.Entities.Employees;
using FluentValidation;
using MediatR;

namespace Application.UseCases.Employees.Commands.UpdateEmployee;

public sealed record UpdateEmployeeCommand(Guid Id, EmployeeInput Input) : IRequest<Result<EmployeeDetail>>;

public sealed class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(command => command.Input).Custom((input, context) =>
        {
            foreach (var error in EmployeeValidation.Validate(input, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)))
                context.AddFailure(new FluentValidation.Results.ValidationFailure(error.PropertyName, error.Description) { ErrorCode = error.Code });
        });
    }
}
