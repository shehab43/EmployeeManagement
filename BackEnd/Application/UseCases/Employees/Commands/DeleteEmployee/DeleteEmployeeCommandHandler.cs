using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Commands.DeleteEmployee;

public sealed class DeleteEmployeeCommandHandler(IEmployeeRepository employees,
    IGenericRepository<EmployeePayComponent> components) : IRequestHandler<DeleteEmployeeCommand, Result>
{
    public async Task<Result> Handle(DeleteEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdForUpdateAsync(request.Id, cancellationToken);
        if (employee is null) return Result.Failure(EmployeeErrors.NotFound);

        foreach (var component in employee.PayComponents) components.Delete(component);
        employees.Delete(employee);
        return Result.Success();
    }
}
