using System.Linq.Expressions;
using Application.UseCases.Employees.Commands.CreateEmployee;
using Application.Abstractions.Behaviors;
using Domain.Common;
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
        var departments = Departments();
        var types = new MemoryTypes();
        var created = await SendCreate(new(EmployeeCreationTests.Valid), employees, departments, types);
        Assert.True(created.IsSuccess);
        var read = await employees.GetWithItemsAsync(created.Value.Id);
        Assert.Equal("Alex Morgan", read!.FullName);
        Assert.Equal(10000m, read.BaseMonthlySalary);
        var conflict = await SendCreate(new(EmployeeCreationTests.Valid with { Email = " ALEX@example.test " }), employees, departments, types);
        Assert.Equal("Employee.EmailNotUnique", conflict.Error.Code);
        Assert.Single(employees.Rows);
    }

    [Fact]
    public async Task Unavailable_and_deleted_types_fail_without_leaving_a_partial_employee()
    {
        var employees = new MemoryEmployees();
        var types = new MemoryTypes();
        var type = new PayComponentType(Guid.NewGuid(), "Transport", PayComponentKind.Allowance);
        types.Rows.Add(type);
        var departments = Departments();
        var input = EmployeeCreationTests.Valid with { PayComponents = [new(type.Id, 0m)] };
        type.IsDeleted = true;
        var unavailable = await SendCreate(new(input), employees, departments, types);
        Assert.Equal("payComponents[0].payComponentTypeId", Assert.Single(Assert.IsType<Domain.Common.ValidationError>(unavailable.Error).Errors).PropertyName);
        Assert.Empty(employees.Rows);
        type.IsDeleted = false;
        Assert.True((await SendCreate(new(input), employees, departments, types)).IsSuccess);
        Assert.True((await SendCreate(new(input with { Email = "another@example.test" }), employees, departments, types)).IsSuccess);
        Assert.Equal(2, employees.Rows.Count);
        var invalid = await SendCreate(new(input with { Email = "third@example.test", PayComponents = [new(Guid.NewGuid(), 0m)] }), employees, departments, types);
        Assert.True(invalid.IsFailure);
        Assert.Equal(2, employees.Rows.Count);
    }

    [Fact]
    public async Task Fluent_validator_uses_supplied_utc_date_and_preserves_item_paths_and_codes()
    {
        var validator = new CreateEmployeeCommandValidator(new FixedTime(), new MemoryEmployees(), Departments(), new MemoryTypes());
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
        var result = await SendCreate(new(EmployeeCreationTests.Valid), employees, departments, new MemoryTypes());
        Assert.Equal("departmentId", Assert.Single(Assert.IsType<Domain.Common.ValidationError>(result.Error).Errors).PropertyName);
        Assert.Empty(employees.Rows);
    }

    internal static Task<Result<Application.UseCases.Employees.EmployeeDetail>> SendCreate(CreateEmployeeCommand request,
        MemoryEmployees employees, MemoryDepartments departments, MemoryTypes types)
    {
        var handler = new CreateEmployeeCommandHandler(employees, departments, types, new FixedTime());
        return new ValidationBehavior<CreateEmployeeCommand, Result<Application.UseCases.Employees.EmployeeDetail>>(
            [new CreateEmployeeCommandValidator(new FixedTime(), employees, departments, types)])
            .Handle(request, () => handler.Handle(request, default), default);
    }

    internal static MemoryDepartments Departments()
    {
        var departments = new MemoryDepartments();
        departments.Rows.Add(new() { Id = EmployeeCreationTests.Valid.DepartmentId, Name = "Engineering" });
        return departments;
    }

    internal sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
    }

    internal class MemoryEmployees : MemoryRepository<Employee>, IEmployeeRepository
    {
        public MemoryEmployees(IEnumerable<Employee>? employees = null) => Rows.AddRange(employees ?? []);
        public Task<Employee?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetAll().SingleOrDefault(employee => employee.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)));
        public virtual Task<bool> ExistsByEmailAsync(string email, Guid? excludingEmployeeId = null, CancellationToken cancellationToken = default) =>
            AnyAsync(employee => employee.Id != excludingEmployeeId && employee.Email.ToUpper() == email.Trim().ToUpperInvariant(), cancellationToken);
        public Task<PageinatedList<EmployeeSummary>> GetPageAsync(int pageNumber, int pageSize, string? search, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = search?.Trim() ?? string.Empty;
            var query = GetAll().AsEnumerable().Where(employee => employee.FullName.Contains(name, StringComparison.OrdinalIgnoreCase)).OrderBy(employee => employee.Id);
            return Task.FromResult(new PageinatedList<EmployeeSummary>(query.Skip((pageNumber - 1) * pageSize).Take(pageSize)
                .Select(employee => new EmployeeSummary(employee.Id, employee.FullName, employee.Email, employee.JobTitle,
                    employee.DepartmentId, employee.Department.Name, employee.HireDate, employee.BaseMonthlySalary, employee.Status.ToString())).ToList(), pageNumber, pageSize, query.Count()));
        }
        public Task<Employee?> GetWithItemsForUpdateAsync(Guid id, CancellationToken cancellationToken = default) => GetByIdAsync(id, cancellationToken);
        public virtual Task<Employee?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default) => GetByIdAsync(id, cancellationToken);
    }

    internal sealed class MemoryDepartments : MemoryRepository<Department>, IDepartmentRepository
    {
        public Task<IReadOnlyList<Department>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Department>>(GetAll().OrderBy(department => department.Name).ThenBy(department => department.Id).ToArray());
    }
    internal sealed class MemoryComponents : MemoryRepository<EmployeePayComponent>, IEmployeePayComponentRepository;
    internal sealed class MemoryTypes : MemoryRepository<PayComponentType>, IPayComponentTypeRepository
    {
        public int AvailabilityReads { get; private set; }
        public CancellationToken ReadToken { get; private set; }
        public Task<IReadOnlyList<PayComponentType>> GetAvailableByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            AvailabilityReads++;
            ReadToken = cancellationToken;
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<PayComponentType>>(GetAll().AsEnumerable().Where(type => ids.Contains(type.Id) && !PayComponentType.IsCalculated(type.Name)).ToArray());
        }
        public Task<IReadOnlyList<PayComponentType>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PayComponentType>>(GetAll().AsEnumerable().Where(type => !PayComponentType.IsCalculated(type.Name))
                .OrderBy(type => type.Kind).ThenBy(type => type.Name).ThenBy(type => type.Id).ToArray());
    }

    internal class MemoryRepository<T> : IGenericRepository<T> where T : BaseEntity
    {
        public List<T> Rows { get; } = [];
        public bool RejectReads { get; set; }
        public Task<T> AddAsync(T entity, CancellationToken cancellationToken = default) { Rows.Add(entity); return Task.FromResult(entity); }
        public Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) { Rows.AddRange(entities); return Task.CompletedTask; }
        public IQueryable<T> GetAll() => RejectReads ? throw new InvalidOperationException("Invalid basic input accessed the database") : Rows.Where(x => !x.IsDeleted).AsQueryable();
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
