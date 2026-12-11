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
        var references = await EmployeeCatalogReferences.ResolveAsync(request.Input, departments, componentTypes, cancellationToken);
        if (references.IsFailure) return Result.Failure<EmployeeDetail>(references.Error);
        await employees.AddAsync(employee, cancellationToken);
        return EmployeeDetail.From(employee, references.Value.Department, references.Value.Types);
    }
}
