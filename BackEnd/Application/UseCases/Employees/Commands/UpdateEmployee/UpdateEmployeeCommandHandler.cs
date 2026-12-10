using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Departments;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Commands.UpdateEmployee;

public sealed class UpdateEmployeeCommandHandler(IEmployeeRepository employees, IGenericRepository<Department> departments,
    IGenericRepository<PayComponentType> componentTypes, IGenericRepository<EmployeePayComponent> components, TimeProvider timeProvider)
    : IRequestHandler<UpdateEmployeeCommand, Result<EmployeeDetail>>
{
    public async Task<Result<EmployeeDetail>> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetWithItemsForUpdateAsync(request.Id, cancellationToken);
        if (employee is null) return Result.Failure<EmployeeDetail>(EmployeeErrors.NotFound);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var errors = EmployeeValidation.Validate(request.Input, today);
        if (errors.Length > 0) return Result.Failure<EmployeeDetail>(new ValidationError(errors));
        var email = request.Input.Email!.Trim();
        if (await employees.AnyAsync(existing => existing.Id != request.Id && existing.Email.ToUpper() == email.ToUpper(), cancellationToken))
            return Result.Failure<EmployeeDetail>(EmployeeErrors.EmailNotUnique);
        var department = await departments.GetByIdAsync(request.Input.DepartmentId, cancellationToken);
        if (department is null) return Result.Failure<EmployeeDetail>(new ValidationError([
            new("Employee.DepartmentUnavailable", "Select an available department.", ErrorType.Validation, "departmentId")]));
        var items = request.Input.PayComponents!;
        var typeIds = items.Select(item => item.PayComponentTypeId).ToArray();
        var types = await componentTypes.GetAllAsync(type => typeIds.Contains(type.Id), cancellationToken);
        List<Error> typeErrors = [];
        for (var i = 0; i < items.Count; i++)
            if (!types.Any(type => type.Id == items[i].PayComponentTypeId && !PayComponentType.IsCalculated(type.Name)))
                typeErrors.Add(new("Employee.TypeUnavailable", "Select an available fixed pay component type.",
                    ErrorType.Validation, $"payComponents[{i}].payComponentTypeId"));
        if (typeErrors.Count > 0) return Result.Failure<EmployeeDetail>(new ValidationError(typeErrors.ToArray()));
        var omitted = employee.PayComponents.Where(item => !typeIds.Contains(item.PayComponentTypeId)).ToArray();
        var retainedIds = employee.PayComponents.Select(item => item.Id).ToHashSet();
        foreach (var item in omitted) components.Delete(item);
        var updated = employee.Update(request.Input, today);
        if (updated.IsFailure) return Result.Failure<EmployeeDetail>(updated.Error);
        await components.AddRangeAsync(employee.PayComponents.Where(item => !retainedIds.Contains(item.Id)), cancellationToken);
        return EmployeeDetail.From(employee, department, types);
    }
}
