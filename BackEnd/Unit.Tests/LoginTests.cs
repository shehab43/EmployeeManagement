using Application.Abstractions.Authentication;
using Application.Abstractions.Behaviors;
using Application.UseCases.Auth.Commands.Login;
using Domain.Common;
using Domain.Entities.Employees;
using Xunit;
using static Unit.Tests.CreateEmployeeUseCaseTests;

namespace Unit.Tests;

public class LoginTests
{
    [Theory]
    [InlineData("alex@example.test", "correct", true)]
    [InlineData("alex@example.test", "wrong", false)]
    [InlineData("missing@example.test", "correct", false)]
    public async Task Login_issues_a_token_only_for_an_active_credentialed_employee(string email, string password, bool succeeds)
    {
        var employee = Employee.Create(EmployeeCreationTests.Valid, EmployeeCreationTests.Today).Value;
        employee.ProvisionCredentials("stored-hash", EmployeeRole.Employee);
        var employees = new MemoryEmployees([employee]);
        var command = new LoginCommand(email, password);
        var result = await new ValidationBehavior<LoginCommand, Result<LoginResponse>>([new LoginCommandValidator()])
            .Handle(command, () => new LoginCommandHandler(employees, new FakeHasher(), new FakeTokens()).Handle(command, default), default);
        if (succeeds)
        {
            Assert.True(result.IsSuccess);
            Assert.Equal(employee.Id, result.Value.EmployeeId);
            Assert.Equal("Employee", result.Value.Role);
            Assert.Equal("issued-token", result.Value.AccessToken);
        }
        else Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string password) => password;
        public bool Verify(string password, string passwordHash) => password == "correct" && passwordHash == "stored-hash";
    }
    private sealed class FakeTokens : ITokenProvider
    {
        public IssuedAccessToken CreateAccessToken(Guid employeeId, string email, string role) =>
            new("issued-token", new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero));
    }
}
