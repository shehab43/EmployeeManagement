using Application.UseCases.Employees.Queries.GetEmployeePayslip;
using Domain.Entities.Employees;
using Xunit;

namespace Unit.Tests;

public class EmployeePayslipTests
{
    [Fact]
    public async Task Query_propagates_cancellation_to_the_current_input_read()
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        var employees = new CancellableEmployees();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new GetEmployeePayslipQueryHandler(employees, PayrollCalculatorTests.Rules).Handle(new(Guid.NewGuid(), new(2026, 12, 1)), cts.Token));
        Assert.Equal(cts.Token, employees.ReadToken);
    }

    private sealed class CancellableEmployees : CreateEmployeeUseCaseTests.MemoryRepository<Employee>, Domain.Abstractions.Contracts.IEmployeeRepository
    {
        public CancellationToken ReadToken { get; private set; }
        public Task<Employee?> GetWithItemsForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            GetByIdForUpdateAsync(id, cancellationToken);
        public Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            ReadToken = cancellationToken;
            cancellationToken.ThrowIfCancellationRequested();
            return GetByIdAsync(id, cancellationToken);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(31)]
    public async Task First_or_last_hire_day_and_future_period_use_full_current_salary(int day)
    {
        var employees = new CreateEmployeeUseCaseTests.MemoryEmployees();
        var input = EmployeeCreationTests.Valid with { HireDate = new(2026, 12, day) };
        var employee = Employee.Create(input, new(2026, 12, 31)).Value;
        employees.Rows.Add(employee);
        var handler = new GetEmployeePayslipQueryHandler(employees, PayrollCalculatorTests.Rules);
        foreach (var period in new[] { new DateOnly(2026, 12, 1), new DateOnly(9999, 12, 1) })
        {
            var result = await handler.Handle(new(employee.Id, period), default);
            Assert.True(result.IsSuccess);
            Assert.Equal(10000m, result.Value.BaseMonthlySalary);
            Assert.Equal(9000m, result.Value.Totals.NetPay);
        }
        Assert.True(employee.Update(input with { BaseMonthlySalary = 20000m }, new(2026, 12, 31)).IsSuccess);
        Assert.Equal(20000m, (await handler.Handle(new(employee.Id, new(2026, 12, 1)), default)).Value.BaseMonthlySalary);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Missing_or_deleted_employee_is_not_found(bool deleted)
    {
        var employees = new CreateEmployeeUseCaseTests.MemoryEmployees();
        var employee = Employee.Create(EmployeeCreationTests.Valid with { Status = EmployeeStatus.Inactive }, EmployeeCreationTests.Today).Value;
        employee.IsDeleted = deleted;
        if (deleted) employees.Rows.Add(employee);
        var result = await new GetEmployeePayslipQueryHandler(employees, PayrollCalculatorTests.Rules)
            .Handle(new(employee.Id, new(2020, 1, 1)), default);
        Assert.Equal("Employee.NotFound", result.Error.Code);
        Assert.Equal(404, Web.Api.Infrastructure.ProblemDetailsMapper.GetStatusCode(result.Error.Type));
    }

    [Fact]
    public async Task Query_pipeline_never_opens_a_transaction_or_saves()
    {
        var employees = new CreateEmployeeUseCaseTests.MemoryEmployees();
        var employee = Employee.Create(EmployeeCreationTests.Valid with { HireDate = new(2020, 1, 1), BaseMonthlySalary = 100m }, EmployeeCreationTests.Today).Value;
        employees.Rows.Add(employee);
        var query = new GetEmployeePayslipQuery(employee.Id, new(2026, 12, 1));
        var handler = new GetEmployeePayslipQueryHandler(employees, PayrollCalculatorTests.Rules);
        var pipeline = new Application.Abstractions.Behaviors.TransactionBehavior<GetEmployeePayslipQuery, Domain.Common.Result<EmployeePayslip>>(new NoPersistence());
        var result = await pipeline.Handle(query, () => handler.Handle(query, default), default);
        Assert.Equal(95m, result.Value.Totals.NetPay);
        Assert.Equal(100m, employee.BaseMonthlySalary);
    }

    private sealed class NoPersistence : Application.Abstractions.Persistence.ITransactionManager
    {
        public bool HasActiveTransaction => throw new InvalidOperationException("Query accessed write transactions");
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Query saved");
        public void DiscardChanges() => throw new InvalidOperationException("Query discarded");
        public Task<Application.Abstractions.Persistence.ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Query opened transaction");
    }

    [Theory]
    [InlineData(2026, 11)]
    [InlineData(2025, 12)]
    public async Task Calendar_month_before_hire_is_rejected(int year, int month)
    {
        var employees = new CreateEmployeeUseCaseTests.MemoryEmployees();
        var employee = Employee.Create(EmployeeCreationTests.Valid with { HireDate = new(2026, 12, 1) }, EmployeeCreationTests.Today).Value;
        employees.Rows.Add(employee);
        var result = await new GetEmployeePayslipQueryHandler(employees, PayrollCalculatorTests.Rules)
            .Handle(new(employee.Id, new(year, month, 1)), default);
        Assert.Equal("Employee.NotYetHired", result.Error.Code);
        Assert.Equal(Domain.Common.ErrorType.Conflict, result.Error.Type);
    }

    [Fact]
    public async Task Current_inactive_status_wins_over_pre_hire_period()
    {
        var employees = new CreateEmployeeUseCaseTests.MemoryEmployees();
        var employee = Employee.Create(EmployeeCreationTests.Valid with { HireDate = new(2026, 12, 31), Status = EmployeeStatus.Inactive }, new(2026, 12, 31)).Value;
        employees.Rows.Add(employee);
        var result = await new GetEmployeePayslipQueryHandler(employees, PayrollCalculatorTests.Rules)
            .Handle(new(employee.Id, new(2025, 1, 1)), default);
        Assert.Equal("Employee.Inactive", result.Error.Code);
        Assert.Equal(Domain.Common.ErrorType.Conflict, result.Error.Type);
    }
}
