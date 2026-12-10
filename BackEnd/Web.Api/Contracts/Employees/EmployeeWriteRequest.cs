using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using Application.UseCases.Employees.Commands.CreateEmployee;
using Domain.Common;
using Domain.Entities.Employees;

namespace Web.Api.Contracts.Employees;

public sealed record EmployeeItemRequest(Guid? TypeId,
    [property: Description("Invariant decimal string with at most two fractional digits; non-negative decimal(18,2).")]
    string? Amount);

public sealed record EmployeeWriteRequest(string? FullName, string? Email, string? JobTitle, string? Department,
    [property: Description("Required date in yyyy-MM-dd; must not be in the future (UTC).")] string? HireDate,
    [property: Description("Required positive invariant decimal string, at most two fractional digits, within decimal(18,2). Never a JSON number.")]
    string? BaseMonthlySalary,
    [property: Description("Required: Active or Inactive.")] string? Status,
    EmployeeItemRequest?[]? Allowances, EmployeeItemRequest?[]? Deductions)
{
    private static readonly Regex MoneyPattern = new(@"^-?[0-9]+(?:\.[0-9]{1,2})?$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    public Result<CreateEmployeeCommand> ToCommand()
    {
        List<Error> errors = [];
        void Invalid(string path, string message) => errors.Add(new("Employee.InputInvalid", message, ErrorType.Validation, path));
        decimal Money(string? text, string path)
        {
            if (text is null || !MoneyPattern.IsMatch(text) || !decimal.TryParse(text,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            {
                Invalid(path, "Enter an invariant decimal string with at most two decimal places.");
                return 0m;
            }
            return value;
        }
        var salary = Money(BaseMonthlySalary, "baseMonthlySalary");
        if (!DateOnly.TryParseExact(HireDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var hireDate))
            Invalid("hireDate", "Enter a date in yyyy-MM-dd format.");
        var status = Status switch { "Active" => EmployeeStatus.Active, "Inactive" => EmployeeStatus.Inactive, _ => (EmployeeStatus)(-1) };
        if (!Enum.IsDefined(status)) Invalid("status", "Select Active or Inactive.");
        EmployeeItemInput[]? Items(EmployeeItemRequest?[]? items, string field) => items?.Select((item, index) =>
        {
            if (item?.TypeId is null) Invalid($"{field}[{index}].typeId", "Select a type.");
            return new EmployeeItemInput(item?.TypeId ?? Guid.Empty, Money(item?.Amount, $"{field}[{index}].amount"));
        }).ToArray();
        var allowances = Items(Allowances, "allowances");
        var deductions = Items(Deductions, "deductions");
        return errors.Count > 0 ? Result.Failure<CreateEmployeeCommand>(new ValidationError(errors.ToArray())) :
            new CreateEmployeeCommand(new(FullName, Email, JobTitle, Department, hireDate, salary, status, allowances, deductions));
    }
}
