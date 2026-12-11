using Application.Abstractions.Authentication;
using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Auth.Commands.Login;

public sealed class LoginCommandHandler(IEmployeeRepository employees, IPasswordHasher hasher, ITokenProvider tokens)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    // This hash belongs to no account; it keeps absent-account verification on the normal PBKDF2 path.
    private const string DummyHash = "74987DD4A8D975B394EC7B8EE5D69D87B72680239CC10017307B88F194AF7E3C-00000000000000000000000000000000";

    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByEmailAsync(request.Email!, cancellationToken);
        var hash = employee?.PasswordHash ?? DummyHash;
        var valid = hasher.Verify(request.Password!, hash);
        if (!valid || employee is null || employee.PasswordHash is null || employee.Status != EmployeeStatus.Active)
            return Result.Failure<LoginResponse>(AuthErrors.InvalidCredentials);
        var issued = tokens.CreateAccessToken(employee.Id, employee.Email, employee.Role.ToString());
        return new LoginResponse(issued.Value, issued.ExpiresAt, employee.Id, employee.Role.ToString());
    }
}
