using Application.UseCases.Employees.Queries.GetEmployees;
using Xunit;

namespace Unit.Tests;

public class GetEmployeesTests
{
    [Theory]
    [InlineData(0, 20, "pageNumber")]
    [InlineData(-1, 20, "pageNumber")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, 101, "pageSize")]
    [InlineData(int.MaxValue, 100, "pageNumber")]
    public async Task Invalid_pagination_has_field_errors(int page, int size, string field)
    {
        var result = await new GetEmployeesQueryValidator().ValidateAsync(new GetEmployeesQuery(page, size));
        Assert.Contains(result.Errors, error => error.PropertyName == field
            && error.ErrorCode.StartsWith("Employees."));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    [InlineData(int.MaxValue, 1)]
    public async Task Valid_pagination_is_accepted(int page, int size)
    {
        Assert.True((await new GetEmployeesQueryValidator().ValidateAsync(new GetEmployeesQuery(page, size))).IsValid);
    }
}
