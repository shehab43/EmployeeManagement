using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using Domain.Payroll;
using MediatR;

namespace Application.UseCases.Employees.Queries.GetEmployeePayslip;

public sealed record GetEmployeePayslipQuery(Guid Id, DateOnly Month) : IRequest<Result<EmployeePayslip>>;
public sealed record PayslipItem(Guid PayComponentTypeId, string PayComponentTypeName, decimal Amount);
public sealed record EmployeePayslip(Guid EmployeeId, string FullName, DateOnly Month, decimal BaseMonthlySalary,
    IReadOnlyList<PayslipItem> Allowances, IReadOnlyList<PayslipItem> Deductions, PayrollResult Totals);

public sealed class GetEmployeePayslipQueryHandler(IEmployeeRepository employees, PayrollRules rules)
    : IRequestHandler<GetEmployeePayslipQuery, Result<EmployeePayslip>>
{
    public async Task<Result<EmployeePayslip>> Handle(GetEmployeePayslipQuery request, CancellationToken cancellationToken)
    {
        var employee = await employees.GetWithItemsAsync(request.Id, cancellationToken);
        if (employee is null) return Result.Failure<EmployeePayslip>(EmployeeErrors.NotFound);
        if (employee.Status == EmployeeStatus.Inactive) return Result.Failure<EmployeePayslip>(EmployeeErrors.Inactive);
        if (request.Month.Year < employee.HireDate.Year ||
            request.Month.Year == employee.HireDate.Year && request.Month.Month < employee.HireDate.Month)
            return Result.Failure<EmployeePayslip>(EmployeeErrors.NotYetHired);

        PayslipItem[] Items(PayComponentKind kind) => employee.PayComponents
            .Where(item => item.PayComponentType.Kind == kind)
            .Select(item => new PayslipItem(item.PayComponentTypeId, item.PayComponentType.Name, item.Amount))
            .OrderBy(item => item.PayComponentTypeName).ThenBy(item => item.PayComponentTypeId).ToArray();
        var allowances = Items(PayComponentKind.Allowance);
        var deductions = Items(PayComponentKind.Deduction);
        var totals = PayrollCalculator.Calculate(employee.BaseMonthlySalary, allowances.Select(item => item.Amount).ToArray(),
            deductions.Select(item => item.Amount).ToArray(), rules);
        return new EmployeePayslip(employee.Id, employee.FullName, request.Month, employee.BaseMonthlySalary, allowances, deductions, totals);
    }
}
