using Application.Abstractions.Behaviors;
using Domain.Common;
using Domain.Entities.Employees;
using FluentValidation;
using MediatR;
using Web.Api.Infrastructure;
using Xunit;
using Application.UseCases.Employees;
using Application.UseCases.Employees.Commands.CreateEmployee;
using Application.UseCases.Employees.Commands.UpdateEmployee;
using Application.UseCases.Employees.Queries.GetEmployees;
using static Unit.Tests.CreateEmployeeUseCaseTests;

namespace Unit.Tests;

public class ValidationConventionTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Missing_or_invalid_basic_input_is_rejected_before_any_database_read(bool update, bool missing)
    {
        var employees = new MemoryEmployees { RejectReads = true };
        var departments = new MemoryDepartments { RejectReads = true };
        var types = new MemoryTypes { RejectReads = true };
        var input = missing ? null! : EmployeeCreationTests.Valid with { BaseMonthlySalary = -.01m,
            HireDate = EmployeeCreationTests.Today.AddDays(1), PayComponents = [new(Guid.Empty, -.01m)] };
        Result<EmployeeDetail> result;
        if (update)
        {
            var request = new UpdateEmployeeCommand(Guid.NewGuid(), input);
            result = await new ValidationBehavior<UpdateEmployeeCommand, Result<EmployeeDetail>>(
                [new UpdateEmployeeCommandValidator(new FixedTime(), employees, departments, types)])
                .Handle(request, () => throw new InvalidOperationException("Invalid request reached handler"), default);
        }
        else
        {
            var request = new CreateEmployeeCommand(input);
            result = await new ValidationBehavior<CreateEmployeeCommand, Result<EmployeeDetail>>(
                [new CreateEmployeeCommandValidator(new FixedTime(), employees, departments, types)])
                .Handle(request, () => throw new InvalidOperationException("Invalid request reached handler"), default);
        }
        var errors = Assert.IsType<ValidationError>(result.Error).Errors;
        Assert.Equal(400, ProblemDetailsMapper.GetStatusCode(result.Error.Type));
        if (missing) Assert.Equal("Employee.InputInvalid", Assert.Single(errors).Code);
        else
        {
            Assert.Equal(4, errors.Length);
            Assert.Contains(errors, error => error.PropertyName == "hireDate" && error.Code == "Employee.HireDateInvalid");
            Assert.Contains(errors, error => error.PropertyName == "baseMonthlySalary" && error.Code == "Employee.SalaryInvalid");
            Assert.Contains(errors, error => error.PropertyName == "payComponents[0].payComponentTypeId" && error.Code == "Employee.TypeRequired");
            Assert.Contains(errors, error => error.PropertyName == "payComponents[0].amount" && error.Code == "Employee.AmountInvalid");
        }
    }

    [Fact]
    public async Task Component_availability_is_batched_and_preserves_cancellation()
    {
        var types = new MemoryTypes();
        types.Rows.AddRange([new(Guid.NewGuid(), "Housing", PayComponentKind.Allowance), new(Guid.NewGuid(), "Loan repayment", PayComponentKind.Deduction)]);
        using var cts = new CancellationTokenSource();
        var request = new CreateEmployeeCommand(EmployeeCreationTests.Valid with { PayComponents = types.Rows.Select(type => new EmployeePayComponentInput(type.Id, 0m)).ToArray() });
        var result = await new CreateEmployeeCommandValidator(new FixedTime(), new MemoryEmployees(), Departments(), types).ValidateAsync(request, cts.Token);
        Assert.True(result.IsValid);
        Assert.Equal(1, types.AvailabilityReads);
        Assert.Equal(cts.Token, types.ReadToken);
    }

    [Fact]
    public async Task Invalid_department_stops_component_database_checks()
    {
        var types = new MemoryTypes { RejectReads = true };
        var result = await new CreateEmployeeCommandValidator(new FixedTime(), new MemoryEmployees(), new MemoryDepartments(), types)
            .ValidateAsync(new CreateEmployeeCommand(EmployeeCreationTests.Valid with { PayComponents = [new(Guid.NewGuid(), 0m)] }));
        Assert.Equal("Employee.DepartmentUnavailable", Assert.Single(result.Errors).ErrorCode);
        Assert.Equal(0, types.AvailabilityReads);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Email_conflict_precedes_catalog_checks_and_preserves_409(bool update)
    {
        var employees = new MemoryEmployees();
        var existing = Employee.Create(EmployeeCreationTests.Valid, EmployeeCreationTests.Today).Value;
        employees.Rows.Add(existing);
        var target = Employee.Create(EmployeeCreationTests.Valid with { Email = "target@example.test" }, EmployeeCreationTests.Today).Value;
        employees.Rows.Add(target);
        var departments = new MemoryDepartments { RejectReads = true };
        var types = new MemoryTypes { RejectReads = true };
        Result<EmployeeDetail> result;
        if (update)
        {
            var request = new UpdateEmployeeCommand(target.Id, EmployeeCreationTests.Valid);
            result = await new ValidationBehavior<UpdateEmployeeCommand, Result<EmployeeDetail>>(
                [new UpdateEmployeeCommandValidator(new FixedTime(), employees, departments, types)])
                .Handle(request, () => throw new InvalidOperationException("Conflict reached handler"), default);
        }
        else result = await SendCreate(new(EmployeeCreationTests.Valid), employees, departments, types);
        Assert.Equal("Employee.EmailNotUnique", result.Error.Code);
        Assert.Equal("email", result.Error.PropertyName);
        Assert.Equal(409, ProblemDetailsMapper.GetStatusCode(result.Error.Type));
    }

    [Fact]
    public async Task Missing_update_target_reaches_not_found_handling_without_catalog_validation()
    {
        var employees = new MemoryEmployees();
        var departments = new MemoryDepartments { RejectReads = true };
        var types = new MemoryTypes { RejectReads = true };
        var request = new UpdateEmployeeCommand(Guid.Empty, EmployeeCreationTests.Valid);
        var handler = new UpdateEmployeeCommandHandler(employees, departments, types, new MemoryComponents(), new FixedTime());
        var result = await new ValidationBehavior<UpdateEmployeeCommand, Result<EmployeeDetail>>(
            [new UpdateEmployeeCommandValidator(new FixedTime(), employees, departments, types)])
            .Handle(request, () => handler.Handle(request, default), default);
        Assert.Equal("Employee.NotFound", result.Error.Code);
        Assert.Equal(404, ProblemDetailsMapper.GetStatusCode(result.Error.Type));
    }

    [Fact]
    public async Task Pagination_descriptions_match_the_pre_refactoring_FluentValidation_defaults()
    {
        var previous = new InlineValidator<GetEmployeesQuery>();
        previous.RuleFor(request => request.PageNumber).GreaterThanOrEqualTo(1).OverridePropertyName("pageNumber");
        previous.RuleFor(request => request.PageSize).InclusiveBetween(1, 100).OverridePropertyName("pageSize");
        var request = new GetEmployeesQuery(0, 101);
        var expected = await previous.ValidateAsync(request);
        var actual = await new GetEmployeesQueryValidator().ValidateAsync(request);
        Assert.Equal(expected.Errors.Select(error => (error.PropertyName, error.ErrorMessage)), actual.Errors.Select(error => (error.PropertyName, error.ErrorMessage)));
    }

    [Fact]
    public async Task Repository_validation_preserves_business_conflict_code_field_and_HTTP_status()
    {
        var result = await new ValidationBehavior<ConflictRequest, Result<Guid>>([new ConflictValidator()])
            .Handle(new("reserved@example.test"), () => throw new InvalidOperationException("Invalid request reached execution"), default);

        Assert.True(result.IsFailure);
        Assert.Equal("Employee.EmailNotUnique", result.Error.Code);
        Assert.Equal("This email address is already in use.", result.Error.Description);
        Assert.Equal("email", result.Error.PropertyName);
        Assert.Equal(409, ProblemDetailsMapper.GetStatusCode(result.Error.Type));
    }

    private sealed record ConflictRequest(string Email) : IRequest<Result<Guid>>;

    [Fact]
    public async Task Basic_validation_retains_400_when_multiple_validators_report_different_classifications()
    {
        var basic = new InlineValidator<ConflictRequest>();
        basic.RuleFor(request => request.Email).Must(_ => false).WithMessage("Enter a full name.")
            .WithErrorCode("Employee.InvalidText").OverridePropertyName("fullName");
        var result = await new ValidationBehavior<ConflictRequest, Result<Guid>>([new ConflictValidator(), basic])
            .Handle(new("reserved@example.test"), () => throw new InvalidOperationException("Invalid request reached handler"), default);
        var errors = Assert.IsType<ValidationError>(result.Error).Errors;
        Assert.Equal(400, ProblemDetailsMapper.GetStatusCode(result.Error.Type));
        Assert.Equal(["email", "fullName"], errors.Select(error => error.PropertyName));
    }

    private sealed class ConflictValidator : AbstractValidator<ConflictRequest>
    {
        public ConflictValidator() => RuleFor(request => request.Email)
            .MustAsync((_, _) => Task.FromResult(false))
            .WithMessage(EmployeeErrors.EmailNotUnique.Description)
            .WithErrorCode(EmployeeErrors.EmailNotUnique.Code)
            .WithState(_ => EmployeeErrors.EmailNotUnique)
            .OverridePropertyName("email");
    }
}
