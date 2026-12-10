using Domain.Entities.Employees;
using Xunit;

namespace Unit.Tests;

public class EmployeeCreationTests
{
    internal static readonly DateOnly Today = new(2026, 12, 10);
    internal static EmployeeInput Valid => new("  Alex Morgan  ", " alex@example.test ", " Engineer ",
        " Engineering ", Today, 10000m, EmployeeStatus.Active, [], []);

    [Fact]
    public void Create_accepts_today_empty_items_and_trims_only_surrounding_text()
    {
        var result = Employee.Create(Valid with { FullName = "  Alex  Morgan  " }, Today);
        Assert.True(result.IsSuccess);
        Assert.Equal("Alex  Morgan", result.Value.FullName);
        Assert.Equal("alex@example.test", result.Value.Email);
        Assert.Empty(result.Value.Allowances);
        Assert.Empty(result.Value.Deductions);
    }

    [Theory]
    [InlineData("fullName")]
    [InlineData("email")]
    [InlineData("jobTitle")]
    [InlineData("department")]
    [InlineData("hireDate")]
    [InlineData("baseMonthlySalary")]
    [InlineData("status")]
    [InlineData("allowances")]
    [InlineData("deductions")]
    public void Invalid_input_returns_field_errors_without_creating_an_employee(string field)
    {
        var input = field switch
        {
            "fullName" => Valid with { FullName = "  " },
            "email" => Valid with { Email = "invalid" },
            "jobTitle" => Valid with { JobTitle = null },
            "department" => Valid with { Department = " " },
            "hireDate" => Valid with { HireDate = Today.AddDays(1) },
            "baseMonthlySalary" => Valid with { BaseMonthlySalary = 0m },
            "status" => Valid with { Status = (EmployeeStatus)99 },
            "allowances" => Valid with { Allowances = null },
            _ => Valid with { Deductions = null }
        };
        var result = Employee.Create(input, Today);
        Assert.True(result.IsFailure);
        Assert.Contains(Assert.IsType<Domain.Common.ValidationError>(result.Error).Errors,
            error => error.PropertyName == field);
    }

    [Fact]
    public void Text_date_and_salary_boundaries_are_enforced_without_rounding()
    {
        Assert.True(Employee.Create(Valid with { FullName = new('x', 100), Email = new string('a', 247) + "@test.io",
            JobTitle = new('x', 100), Department = new('x', 100), BaseMonthlySalary = 9999999999999999.99m }, Today).IsSuccess);
        foreach (var input in new[] { Valid with { FullName = new('x', 101) }, Valid with { Email = new string('x', 249) + "@test.io" },
            Valid with { JobTitle = new('x', 101) }, Valid with { Department = new('x', 101) }, Valid with { HireDate = default },
            Valid with { BaseMonthlySalary = -1m }, Valid with { BaseMonthlySalary = 1.001m },
            Valid with { BaseMonthlySalary = 10000000000000000m } })
            Assert.True(Employee.Create(input, Today).IsFailure);
        Assert.True(Employee.Create(Valid with { BaseMonthlySalary = .01m, Status = EmployeeStatus.Inactive }, Today).IsSuccess);
    }

    [Fact]
    public void Item_types_are_unique_per_employee_and_zero_is_valid()
    {
        var type = Guid.NewGuid();
        var input = Valid with { Allowances = [new(type, 0m)], Deductions = [new(type, 12.34m)] };
        var first = Employee.Create(input, Today).Value;
        var second = Employee.Create(input, Today).Value;
        Assert.Equal(0m, Assert.Single(first.Allowances).Amount);
        Assert.Equal(12.34m, Assert.Single(first.Deductions).Amount);
        Assert.NotEqual(first.Id, second.Id);
        foreach (var invalid in new[] { input with { Allowances = [new(type, 0m), new(type, 1m)] },
            input with { Deductions = [new(type, 1m), new(type, 2m)] }, input with { Allowances = [new(type, -0.01m)] },
            input with { Deductions = [new(type, .001m)] }, input with { Allowances = [new(type, 10000000000000000m)] },
            input with { Deductions = [new(Guid.Empty, 0m)] } })
            Assert.True(Employee.Create(invalid, Today).IsFailure);
    }

    [Theory]
    [InlineData("Income tax")]
    [InlineData(" social INSURANCE ")]
    public void Calculated_deductions_cannot_be_fixed_types(string name) =>
        Assert.Throws<ArgumentException>(() => new DeductionType(Guid.NewGuid(), name));
}
