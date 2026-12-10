using Application.UseCases.Employees.Commands.DeleteEmployee;
using Domain.Entities.Employees;
using Xunit;
using static Unit.Tests.CreateEmployeeUseCaseTests;

namespace Unit.Tests;

public class DeleteEmployeeUseCaseTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Deleting_employee_removes_current_items_and_repeated_delete_is_not_found(bool withItems)
    {
        var employees = new MemoryEmployees();
        var components = new MemoryRepository<EmployeePayComponent>();
        var employee = Employee.Create(EmployeeCreationTests.Valid with
        { PayComponents = withItems ? [new(Guid.NewGuid(), 0m), new(Guid.NewGuid(), 50m)] : [] }, EmployeeCreationTests.Today).Value;
        var other = Employee.Create(EmployeeCreationTests.Valid with { Email = "other@example.test" }, EmployeeCreationTests.Today).Value;
        employees.Rows.AddRange([employee, other]);
        components.Rows.AddRange(employee.PayComponents);
        var handler = new DeleteEmployeeCommandHandler(employees, components);

        Assert.True((await handler.Handle(new(employee.Id), default)).IsSuccess);
        Assert.Null(await employees.GetByIdAsync(employee.Id));
        Assert.Empty(await components.GetAllAsync());
        Assert.NotNull(await employees.GetByIdAsync(other.Id));
        Assert.Equal("Employee.NotFound", (await handler.Handle(new(employee.Id), default)).Error.Code);
        Assert.Equal("Employee.NotFound", (await handler.Handle(new(Guid.NewGuid()), default)).Error.Code);
    }
}
