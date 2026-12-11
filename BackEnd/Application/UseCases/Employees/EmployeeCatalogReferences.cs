using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Departments;
using Domain.Entities.Employees;

namespace Application.UseCases.Employees;

internal sealed record EmployeeCatalogReferences(Department Department, IReadOnlyList<PayComponentType> Types)
{
    public static async Task<Result<EmployeeCatalogReferences>> ResolveAsync(EmployeeInput input,
        IDepartmentRepository departments, IPayComponentTypeRepository componentTypes,
        CancellationToken cancellationToken)
    {
        var department = await departments.GetByIdAsync(input.DepartmentId, cancellationToken);
        if (department is null) return Result.Failure<EmployeeCatalogReferences>(new ValidationError([EmployeeErrors.DepartmentUnavailable]));

        var items = input.PayComponents!;
        var typeIds = items.Select(item => item.PayComponentTypeId).ToArray();
        var types = await componentTypes.GetAvailableByIdsAsync(typeIds, cancellationToken);
        List<Error> errors = [];
        for (var i = 0; i < items.Count; i++)
            if (!types.Any(type => type.Id == items[i].PayComponentTypeId))
                errors.Add(EmployeeErrors.At(EmployeeErrors.TypeUnavailable, $"payComponents[{i}].payComponentTypeId"));
        if (errors.Count > 0) return Result.Failure<EmployeeCatalogReferences>(new ValidationError(errors.ToArray()));
        return new EmployeeCatalogReferences(department, types);
    }
}
