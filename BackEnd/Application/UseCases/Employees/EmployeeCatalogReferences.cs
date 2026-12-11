using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Departments;
using Domain.Entities.Employees;

namespace Application.UseCases.Employees;

internal sealed record EmployeeCatalogReferences(Department Department, IReadOnlyList<PayComponentType> Types)
{
    public static async Task<Result<EmployeeCatalogReferences>> ResolveAsync(EmployeeInput input,
        IGenericRepository<Department> departments, IGenericRepository<PayComponentType> componentTypes,
        CancellationToken cancellationToken)
    {
        var department = await departments.GetByIdAsync(input.DepartmentId, cancellationToken);
        if (department is null) return Result.Failure<EmployeeCatalogReferences>(new ValidationError([
            new("Employee.DepartmentUnavailable", "Select an available department.", ErrorType.Validation, "departmentId")]));

        var items = input.PayComponents!;
        var typeIds = items.Select(item => item.PayComponentTypeId).ToArray();
        var types = await componentTypes.GetAllAsync(type => typeIds.Contains(type.Id), cancellationToken);
        List<Error> errors = [];
        for (var i = 0; i < items.Count; i++)
            if (!types.Any(type => type.Id == items[i].PayComponentTypeId && !PayComponentType.IsCalculated(type.Name)))
                errors.Add(new("Employee.TypeUnavailable", "Select an available fixed pay component type.",
                    ErrorType.Validation, $"payComponents[{i}].payComponentTypeId"));
        if (errors.Count > 0) return Result.Failure<EmployeeCatalogReferences>(new ValidationError(errors.ToArray()));
        return new EmployeeCatalogReferences(department, types);
    }
}
