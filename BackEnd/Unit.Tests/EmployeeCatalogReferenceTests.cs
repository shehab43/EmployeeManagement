using Application.UseCases.Employees.Commands.CreateEmployee;
using Application.UseCases.Employees.Commands.UpdateEmployee;
using Domain.Common;
using Domain.Entities.Departments;
using Domain.Entities.Employees;
using Xunit;
using static Unit.Tests.CreateEmployeeUseCaseTests;

namespace Unit.Tests;

public class EmployeeCatalogReferenceTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Create_and_update_preserve_exact_catalog_errors_and_leave_employee_items_unchanged(bool update, bool missingDepartment)
    {
        var departments = new MemoryDepartments();
        departments.Rows.Add(new() { Id = EmployeeCreationTests.Valid.DepartmentId, Name = "Engineering" });
        var types = new MemoryTypes();
        var housing = new PayComponentType(Guid.NewGuid(), "Housing", PayComponentKind.Allowance);
        var deleted = new PayComponentType(Guid.NewGuid(), "Loan repayment", PayComponentKind.Deduction) { IsDeleted = true };
        types.Rows.AddRange([housing, deleted]);
        var employees = new MemoryEmployees();
        var components = new MemoryComponents();
        var original = EmployeeCreationTests.Valid with { PayComponents = [new(housing.Id, 100m)] };
        var employee = Employee.Create(original, EmployeeCreationTests.Today).Value;
        var retained = Assert.Single(employee.PayComponents);
        if (update) employees.Rows.Add(employee);
        var input = original with { FullName = "Changed", BaseMonthlySalary = 20000m,
            DepartmentId = missingDepartment ? Guid.NewGuid() : original.DepartmentId,
            PayComponents = [new(housing.Id, 0m), new(Guid.NewGuid(), 1m), new(deleted.Id, 2m)] };

        var request = new UpdateEmployeeCommand(employee.Id, input);
        var handler = new UpdateEmployeeCommandHandler(employees, departments, types, components, new FixedTime());
        var result = update
            ? await new Application.Abstractions.Behaviors.ValidationBehavior<UpdateEmployeeCommand, Result<Application.UseCases.Employees.EmployeeDetail>>(
                [new UpdateEmployeeCommandValidator(new FixedTime(), employees, departments, types)])
                .Handle(request, () => handler.Handle(request, default), default)
            : await SendCreate(new(input), employees, departments, types);

        var errors = Assert.IsType<ValidationError>(result.Error).Errors;
        if (missingDepartment)
        {
            var error = Assert.Single(errors);
            Assert.Equal("departmentId", error.PropertyName);
            Assert.Equal("Employee.DepartmentUnavailable", error.Code);
            Assert.Equal("Select an available department.", error.Description);
            Assert.Equal(ErrorType.Validation, error.Type);
        }
        else
        {
            Assert.Equal(["payComponents[1].payComponentTypeId", "payComponents[2].payComponentTypeId"],
                errors.Select(error => error.PropertyName));
            Assert.All(errors, error => {
                Assert.Equal("Employee.TypeUnavailable", error.Code);
                Assert.Equal("Select an available fixed pay component type.", error.Description);
                Assert.Equal(ErrorType.Validation, error.Type);
            });
        }
        Assert.Equal(update ? 1 : 0, employees.Rows.Count);
        Assert.Equal("Alex Morgan", employee.FullName);
        Assert.Equal(10000m, employee.BaseMonthlySalary);
        Assert.Same(retained, Assert.Single(employee.PayComponents));
        Assert.Equal(100m, retained.Amount);
        Assert.False(retained.IsDeleted);
        Assert.Empty(components.Rows);
    }
}
