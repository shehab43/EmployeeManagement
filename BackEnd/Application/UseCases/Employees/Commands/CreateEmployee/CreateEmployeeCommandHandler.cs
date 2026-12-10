using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using Domain.Entities.Departments;
using MediatR;

namespace Application.UseCases.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandHandler(IEmployeeRepository employees, IGenericRepository<Department> departments,
    IGenericRepository<PayComponentType> componentTypes, TimeProvider timeProvider)
    : IRequestHandler<CreateEmployeeCommand, Result<EmployeeDetail>>
{
    public async Task<Result<EmployeeDetail>> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var result = Employee.Create(request.Input, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));
        if (result.IsFailure) return Result.Failure<EmployeeDetail>(result.Error);
        var employee = result.Value;
        if (await employees.AnyAsync(existing => existing.Email.ToUpper() == employee.Email.ToUpper(), cancellationToken))
            return Result.Failure<EmployeeDetail>(EmployeeErrors.EmailNotUnique);
        var department = await departments.GetByIdAsync(employee.DepartmentId, cancellationToken);
        if (department is null) return Result.Failure<EmployeeDetail>(new ValidationError([
            new("Employee.DepartmentUnavailable", "Select an available department.", ErrorType.Validation, "departmentId")]));
        var typeIds = employee.PayComponents.Select(item => item.PayComponentTypeId).ToArray();
        var types = await componentTypes.GetAllAsync(type => typeIds.Contains(type.Id), cancellationToken);
        List<Error> errors = [];
        for (var i = 0; i < request.Input.PayComponents!.Count; i++)
            if (!types.Any(type => type.Id == request.Input.PayComponents[i].PayComponentTypeId && !PayComponentType.IsCalculated(type.Name)))
                errors.Add(new("Employee.TypeUnavailable", "Select an available fixed pay component type.",
                    ErrorType.Validation, $"payComponents[{i}].payComponentTypeId"));
        if (errors.Count > 0) return Result.Failure<EmployeeDetail>(new ValidationError(errors.ToArray()));
        await employees.AddAsync(employee, cancellationToken);
        return EmployeeDetail.From(employee, department, types);
    }
}
