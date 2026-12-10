using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandHandler(IEmployeeRepository employees, IGenericRepository<AllowanceType> allowanceTypes,
    IGenericRepository<DeductionType> deductionTypes, TimeProvider timeProvider)
    : IRequestHandler<CreateEmployeeCommand, Result<EmployeeDetail>>
{
    public async Task<Result<EmployeeDetail>> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var result = Employee.Create(request.Input, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));
        if (result.IsFailure) return Result.Failure<EmployeeDetail>(result.Error);
        var employee = result.Value;
        if (await employees.AnyAsync(existing => existing.Email.ToUpper() == employee.Email.ToUpper(), cancellationToken))
            return Result.Failure<EmployeeDetail>(EmployeeErrors.EmailNotUnique);
        var allowanceIds = employee.Allowances.Select(item => item.AllowanceTypeId).ToArray();
        var deductionIds = employee.Deductions.Select(item => item.DeductionTypeId).ToArray();
        var allowances = await allowanceTypes.GetAllAsync(type => allowanceIds.Contains(type.Id), cancellationToken);
        var deductions = await deductionTypes.GetAllAsync(type => deductionIds.Contains(type.Id), cancellationToken);
        List<Error> errors = [];
        for (var i = 0; i < request.Input.Allowances!.Count; i++)
            if (!allowances.Any(type => type.Id == request.Input.Allowances[i].TypeId))
                errors.Add(Unavailable($"allowances[{i}].typeId"));
        for (var i = 0; i < request.Input.Deductions!.Count; i++)
            if (!deductions.Any(type => type.Id == request.Input.Deductions[i].TypeId && !DeductionType.IsCalculated(type.Name)))
                errors.Add(Unavailable($"deductions[{i}].typeId"));
        if (errors.Count > 0) return Result.Failure<EmployeeDetail>(new ValidationError(errors.ToArray()));
        await employees.AddAsync(employee, cancellationToken);
        return EmployeeDetail.From(employee, allowances, deductions);
    }

    private static Error Unavailable(string path) => new("Employee.TypeUnavailable", "Select an available fixed item type.", ErrorType.Validation, path);
}
