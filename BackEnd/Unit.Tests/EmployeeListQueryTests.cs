using System.Linq.Expressions;
using Application.Abstractions.Pageination;
using Application.UseCases.Employees.Queries.GetEmployees;
using Domain.Entities;
using Domain.Entities.Employees;
using Xunit;

namespace Unit.Tests;

public class EmployeeListQueryTests
{
    [Fact]
    public async Task Search_matches_trimmed_case_insensitive_name_and_pages_in_id_order()
    {
        var pagination = new MemoryPagination([
            Employee("00000000-0000-0000-0000-000000000003", "Alice Jones"),
            Employee("00000000-0000-0000-0000-000000000001", "ALICE Smith"),
            Employee("00000000-0000-0000-0000-000000000002", "Bob Green")]);
        var result = await new GetEmployeesQueryHandler(pagination).Handle(new(2, 1, "  aLiCe  "), default);
        Assert.True(result.IsSuccess);
        Assert.Equal("Alice Jones", Assert.Single(result.Value.Items).FullName);
        Assert.Equal(2, result.Value.PageCount);
        Assert.True(result.Value.HasPreviousPage);
        Assert.False(result.Value.HasNextPage);
    }

    [Theory]
    [InlineData(null, 3)]
    [InlineData("  ", 3)]
    [InlineData("missing", 0)]
    public async Task Blank_search_returns_all_and_unmatched_search_returns_empty(string? search, int count)
    {
        var result = await new GetEmployeesQueryHandler(new MemoryPagination([
            Employee(Guid.NewGuid().ToString(), "Alice"), Employee(Guid.NewGuid().ToString(), "Bob"),
            Employee(Guid.NewGuid().ToString(), "Cleo")])).Handle(new(1, 20, search), default);
        Assert.Equal(count, result.Value.Items.Count);
        Assert.False(result.Value.HasNextPage);
        Assert.False(result.Value.HasPreviousPage);
    }

    private static Employee Employee(string id, string name)
    {
        var employee = Domain.Entities.Employees.Employee.Create(EmployeeCreationTests.Valid with {
            FullName = name, Email = "sample@example.test", HireDate = new(2020, 1, 1)
        }, EmployeeCreationTests.Today).Value;
        employee.Id = Guid.Parse(id);
        // The in-memory query fixture hydrates the navigation normally populated by EF.
        typeof(Employee).GetProperty(nameof(Domain.Entities.Employees.Employee.Department))!.SetValue(employee,
            new Domain.Entities.Departments.Department { Id = employee.DepartmentId, Name = "Engineering" });
        return employee;
    }

    private sealed class MemoryPagination(Employee[] employees) : IPaginationService
    {
        public Task<PageinatedList<T>> CreateAsync<TEntity, T>(Expression<Func<TEntity, T>> selector,
            int pageSize, int pageNumber, Expression<Func<TEntity, bool>>? filter = null,
            CancellationToken cancellationToken = default) where TEntity : BaseEntity
        {
            cancellationToken.ThrowIfCancellationRequested();
            var query = employees.Cast<TEntity>().AsQueryable();
            if (filter is not null) query = query.Where(filter);
            return Task.FromResult(new PageinatedList<T>(query.OrderBy(x => x.Id)
                .Skip((pageNumber - 1) * pageSize).Take(pageSize).Select(selector).ToList(),
                pageNumber, pageSize, query.Count()));
        }
    }
}
