using Application.UseCases.Employees;
using Application.UseCases.Employees.Commands.UpdateEmployee;
using Domain.Common;
using Domain.Entities.Departments;
using Domain.Entities.Employees;
using Xunit;
using static Unit.Tests.CreateEmployeeUseCaseTests;

namespace Unit.Tests;

public class UpdateEmployeeUseCaseTests
{
    [Fact]
    public async Task Update_accepts_own_email_and_reloads_new_department_status_and_mixed_items()
    {
        var fixture = new Fixture();
        var result = await fixture.Send(fixture.Update);
        Assert.True(result.IsSuccess);
        Assert.Equal("Finance", result.Value.DepartmentName);
        Assert.Equal("Inactive", result.Value.Status);
        Assert.Equal("alex@example.test", result.Value.Email);
        var read = await fixture.Employees.GetWithItemsAsync(fixture.Employee.Id);
        var detail = EmployeeDetail.From(read!, fixture.Departments.Rows[1], fixture.Types.Rows);
        Assert.Equal(result.Value.DepartmentId, detail.DepartmentId);
        Assert.Equal(result.Value.PayComponents, detail.PayComponents);
        Assert.Equal(["Housing", "Loan repayment"], detail.PayComponents.Select(item => item.PayComponentTypeName));
        Assert.Equal([0m, 20.25m], detail.PayComponents.Select(item => item.Amount));
    }

    [Theory]
    [InlineData("email")]
    [InlineData("departmentId")]
    [InlineData("payComponents[0].payComponentTypeId")]
    [InlineData("payComponents[1].payComponentTypeId")]
    [InlineData("payComponents[0].amount")]
    [InlineData("baseMonthlySalary")]
    [InlineData("payComponents")]
    public async Task Invalid_or_conflicting_updates_leave_all_inputs_unchanged(string field)
    {
        var fixture = new Fixture();
        var other = Employee.Create(EmployeeCreationTests.Valid with { Email = "reserved@example.test" }, EmployeeCreationTests.Today).Value;
        fixture.Employees.Rows.Add(other);
        var input = field switch
        {
            "email" => fixture.Update with { Email = " RESERVED@example.test " },
            "departmentId" => fixture.Update with { DepartmentId = Guid.NewGuid() },
            "payComponents[0].payComponentTypeId" => fixture.Update with { PayComponents = [new(Guid.NewGuid(), 0m)] },
            "payComponents[1].payComponentTypeId" => fixture.Update with { PayComponents = [new(fixture.Housing, 0m), new(fixture.Housing, 1m)] },
            "payComponents[0].amount" => fixture.Update with { PayComponents = [new(fixture.Housing, .001m)] },
            "baseMonthlySalary" => fixture.Update with { BaseMonthlySalary = 10000000000000000m },
            _ => fixture.Update with { PayComponents = null }
        };
        var result = await fixture.Send(input);
        Assert.True(result.IsFailure);
        if (field == "email") Assert.Equal("Employee.EmailNotUnique", result.Error.Code);
        else Assert.Contains(Assert.IsType<ValidationError>(result.Error).Errors, error => error.PropertyName == field);
        Assert.Equal("Alex Morgan", fixture.Employee.FullName);
        Assert.Equal(EmployeeCreationTests.Valid.DepartmentId, fixture.Employee.DepartmentId);
        Assert.Equal(EmployeeStatus.Active, fixture.Employee.Status);
        Assert.Equal(10000m, fixture.Employee.BaseMonthlySalary);
        Assert.Equal(100m, Assert.Single(fixture.Employee.PayComponents).Amount);
        Assert.Empty(fixture.Components.Rows);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Missing_and_deleted_employee_return_exact_not_found(bool deleted)
    {
        var fixture = new Fixture();
        fixture.Employee.IsDeleted = deleted;
        var result = await fixture.Send(fixture.Update, deleted ? fixture.Employee.Id : Guid.NewGuid());
        Assert.Equal("Employee.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task Deleted_catalog_references_are_rejected_before_mutation()
    {
        var fixture = new Fixture();
        fixture.Types.Rows[0].IsDeleted = true;
        Assert.True((await fixture.Send(fixture.Update)).IsFailure);
        fixture.Types.Rows[0].IsDeleted = false;
        fixture.Departments.Rows[1].IsDeleted = true;
        Assert.True((await fixture.Send(fixture.Update)).IsFailure);
        Assert.Equal(100m, Assert.Single(fixture.Employee.PayComponents).Amount);
        Assert.Equal(EmployeeCreationTests.Valid.DepartmentId, fixture.Employee.DepartmentId);
    }

    [Fact]
    public async Task Validator_keeps_shared_money_date_status_and_item_field_rules()
    {
        var fixture = new Fixture();
        var validator = new UpdateEmployeeCommandValidator(new FixedTime(), fixture.Employees, fixture.Departments, fixture.Types);
        Assert.True((await validator.ValidateAsync(new UpdateEmployeeCommand(fixture.Employee.Id, fixture.Update))).IsValid);
        var invalid = await validator.ValidateAsync(new UpdateEmployeeCommand(fixture.Employee.Id, fixture.Update with {
            HireDate = EmployeeCreationTests.Today.AddDays(1), Status = (EmployeeStatus)5, PayComponents = [new(fixture.Housing, -.01m)] }));
        Assert.Contains(invalid.Errors, error => error.PropertyName == "hireDate" && error.ErrorCode == "Employee.HireDateInvalid");
        Assert.Contains(invalid.Errors, error => error.PropertyName == "status" && error.ErrorCode == "Employee.StatusInvalid");
        Assert.Contains(invalid.Errors, error => error.PropertyName == "payComponents[0].amount" && error.ErrorCode == "Employee.AmountInvalid");
    }

    private sealed class Fixture
    {
        public readonly Guid Housing = Guid.NewGuid();
        public readonly MemoryEmployees Employees = new();
        public readonly MemoryDepartments Departments = new();
        public readonly MemoryTypes Types = new();
        public readonly MemoryComponents Components = new();
        public Employee Employee { get; }
        public EmployeeInput Update { get; }
        public UpdateEmployeeCommandHandler Handler { get; }
        public Task<Result<EmployeeDetail>> Send(EmployeeInput input, Guid? id = null)
        {
            var request = new UpdateEmployeeCommand(id ?? Employee.Id, input);
            return new Application.Abstractions.Behaviors.ValidationBehavior<UpdateEmployeeCommand, Result<EmployeeDetail>>(
                [new UpdateEmployeeCommandValidator(new FixedTime(), Employees, Departments, Types)])
                .Handle(request, () => Handler.Handle(request, default), default);
        }

        public Fixture()
        {
            Departments.Rows.AddRange([new() { Id = EmployeeCreationTests.Valid.DepartmentId, Name = "Engineering" }, new() { Id = Guid.NewGuid(), Name = "Finance" }]);
            Types.Rows.AddRange([new(Housing, "Housing", PayComponentKind.Allowance), new(Guid.NewGuid(), "Loan repayment", PayComponentKind.Deduction)]);
            Employee = Employee.Create(EmployeeCreationTests.Valid with { PayComponents = [new(Housing, 100m)] }, EmployeeCreationTests.Today).Value;
            Employees.Rows.Add(Employee);
            Update = EmployeeCreationTests.Valid with { FullName = "Updated Alex", Email = " alex@example.test ", DepartmentId = Departments.Rows[1].Id,
                Status = EmployeeStatus.Inactive, PayComponents = [new(Housing, 0m), new(Types.Rows[1].Id, 20.25m)] };
            Handler = new(Employees, Departments, Types, Components, new FixedTime());
        }
    }
}
