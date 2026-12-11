using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Commands.UpdateEmployee;

public sealed class UpdateEmployeeCommandHandler(IEmployeeRepository employees, IDepartmentRepository departments,
    IPayComponentTypeRepository componentTypes, IEmployeePayComponentRepository components, TimeProvider timeProvider)
    : IRequestHandler<UpdateEmployeeCommand, Result<EmployeeDetail>>
{
    public async Task<Result<EmployeeDetail>> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetWithItemsForUpdateAsync(request.Id, cancellationToken);
        if (employee is null) return Result.Failure<EmployeeDetail>(EmployeeErrors.NotFound);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var references = await EmployeeCatalogReferences.ResolveAsync(request.Input, departments, componentTypes, cancellationToken);
        if (references.IsFailure) return Result.Failure<EmployeeDetail>(references.Error);
        var typeIds = request.Input.PayComponents!.Select(item => item.PayComponentTypeId).ToArray();
        var omitted = employee.PayComponents.Where(item => !typeIds.Contains(item.PayComponentTypeId)).ToArray();
        var retainedIds = employee.PayComponents.Select(item => item.Id).ToHashSet();
        foreach (var item in omitted) components.Delete(item);
        var updated = employee.Update(request.Input, today);
        if (updated.IsFailure) return Result.Failure<EmployeeDetail>(updated.Error);
        await components.AddRangeAsync(employee.PayComponents.Where(item => !retainedIds.Contains(item.Id)), cancellationToken);
        return EmployeeDetail.From(employee, references.Value.Department, references.Value.Types);
    }
}
