using Domain.Entities.Employees;
using FluentValidation;

namespace Application.UseCases.Auth.Commands.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(request => request.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(AuthErrors.EmailRequired.Description).WithErrorCode(AuthErrors.EmailRequired.Code)
            .Must(EmployeeValidation.IsEmail).WithMessage(AuthErrors.EmailInvalid.Description).WithErrorCode(AuthErrors.EmailInvalid.Code)
            .OverridePropertyName("email");
        RuleFor(request => request.Password).NotEmpty()
            .WithMessage(AuthErrors.PasswordRequired.Description).WithErrorCode(AuthErrors.PasswordRequired.Code)
            .OverridePropertyName("password");
    }
}
