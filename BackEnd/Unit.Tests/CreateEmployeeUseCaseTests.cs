using System.Linq.Expressions;
using Application.UseCases.Employees.Commands.CreateEmployee;
using Domain.Abstractions.Contracts;
using Domain.Entities;
using Domain.Entities.Departments;
using Domain.Entities.Employees;
using Xunit;

namespace Unit.Tests;

public class CreateEmployeeUseCaseTests
{
    [Fact]
    public async Task Created_employee_can_be_read_with_exact_inputs_and_conflicting_email_is_rejected()
    {
        var employees = new MemoryEmployees();
        var handler = new CreateEmployeeCommandHandler(employees, Departments(),
            new MemoryRepository<PayComponentType>(), new FixedTime());
        var created = await handler.Handle(new(EmployeeCreationTests.Valid), default);
        Assert.True(created.IsSuccess);
        var read = await employees.GetWithItemsAsync(created.Value.Id);
        Assert.Equal("Alex Morgan", read!.FullName);
        Assert.Equal(10000m, read.BaseMonthlySalary);
        var conflict = await handler.Handle(new(EmployeeCreationTests.Valid with { Email = " ALEX@example.test " }), default);
        Assert.Equal("Employee.EmailNotUnique", conflict.Error.Code);
        Assert.Single(employees.Rows);
    }

    [Fact]
    public async Task Unavailable_and_deleted_types_fail_without_leaving_a_partial_employee()
    {
        var employees = new MemoryEmployees();
        var types = new MemoryRepository<PayComponentType>();
        var type = new PayComponentType(Guid.NewGuid(), "Transport", PayComponentKind.Allowance);
        types.Rows.Add(type);
        var handler = new CreateEmployeeCommandHandler(employees, Departments(), types, new FixedTime());
        var input = EmployeeCreationTests.Valid with { PayComponents = [new(type.Id, 0m)] };
        type.IsDeleted = true;
        var unavailable = await handler.Handle(new(input), default);
        Assert.Equal("payComponents[0].payComponentTypeId", Assert.Single(Assert.IsType<Domain.Common.ValidationError>(unavailable.Error).Errors).PropertyName);
        Assert.Empty(employees.Rows);
        type.IsDeleted = false;
        Assert.True((await handler.Handle(new(input), default)).IsSuccess);
        Assert.True((await handler.Handle(new(input with { Email = "another@example.test" }), default)).IsSuccess);
        Assert.Equal(2, employees.Rows.Count);
        var invalid = await handler.Handle(new(input with { Email = "third@example.test", PayComponents = [new(Guid.NewGuid(), 0m)] }), default);
        Assert.True(invalid.IsFailure);
        Assert.Equal(2, employees.Rows.Count);
    }

    [Fact]
    public async Task Fluent_validator_uses_supplied_utc_date_and_preserves_item_paths_and_codes()
    {
        var validator = new CreateEmployeeCommandValidator(new FixedTime());
        Assert.True((await validator.ValidateAsync(new CreateEmployeeCommand(EmployeeCreationTests.Valid))).IsValid);
        var invalid = await validator.ValidateAsync(new CreateEmployeeCommand(EmployeeCreationTests.Valid with { HireDate = EmployeeCreationTests.Today.AddDays(1),
            PayComponents = [new(Guid.NewGuid(), -.01m)] }));
        Assert.Contains(invalid.Errors, error => error.PropertyName == "hireDate" && error.ErrorCode == "Employee.HireDateInvalid");
        Assert.Contains(invalid.Errors, error => error.PropertyName == "payComponents[0].amount" && error.ErrorCode == "Employee.AmountInvalid");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Missing_or_deleted_department_fails_without_an_employee(bool deleted)
    {
        var employees = new MemoryEmployees();
        var departments = Departments();
        if (deleted) departments.Rows[0].IsDeleted = true;
        else departments.Rows.Clear();
        var result = await new CreateEmployeeCommandHandler(employees, departments, new MemoryRepository<PayComponentType>(), new FixedTime())
            .Handle(new(EmployeeCreationTests.Valid), default);
        Assert.Equal("departmentId", Assert.Single(Assert.IsType<Domain.Common.ValidationError>(result.Error).Errors).PropertyName);
        Assert.Empty(employees.Rows);
    }

    private static MemoryRepository<Department> Departments()
    {
        var departments = new MemoryRepository<Department>();
        departments.Rows.Add(new() { Id = EmployeeCreationTests.Valid.DepartmentId, Name = "Engineering" });
        return departments;
    }

    internal sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
    }

    internal sealed class MemoryEmployees : MemoryRepository<Employee>, IEmployeeRepository
    {
        public Task<Employee?> GetWithItemsForUpdateAsync(Guid id, CancellationToken cancellationToken = default) => GetByIdAsync(id, cancellationToken);
        public Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default) => GetByIdAsync(id, cancellationToken);
    }

    internal class MemoryRepository<T> : IGenericRepository<T> where T : BaseEntity
    {
        public List<T> Rows { get; } = [];
        public Task<T> AddAsync(T entity, CancellationToken cancellationToken = default) { Rows.Add(entity); return Task.FromResult(entity); }
        public Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) { Rows.AddRange(entities); return Task.CompletedTask; }
        public IQueryable<T> GetAll() => Rows.Where(x => !x.IsDeleted).AsQueryable();
        public IQueryable<T> GetAll(Expression<Func<T, bool>> expression) => GetAll().Where(expression);
        public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<T>>(GetAll().ToList());
        public Task<IReadOnlyList<T>> GetAllAsync(Expression<Func<T, bool>> expression, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<T>>(GetAll(expression).ToList());
        public Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(GetAll().FirstOrDefault(x => x.Id == id));
        public Task<T?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) => GetByIdAsync(id, cancellationToken);
        public Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> expression, CancellationToken cancellationToken) => Task.FromResult(GetAll(expression).FirstOrDefault());
        public Task<bool> DoesEntityExistAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(GetAll().Any(x => x.Id == id));
        public Task<bool> AnyAsync(Expression<Func<T, bool>> expression, CancellationToken cancellationToken) => Task.FromResult(GetAll(expression).Any());
        public void Delete(T entity) => entity.IsDeleted = true;
        public void UpdateInclude(T entity, params string[] modifiedProperties) => throw new NotSupportedException();
    }
}
