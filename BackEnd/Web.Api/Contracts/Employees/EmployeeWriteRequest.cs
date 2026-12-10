using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using Application.UseCases.Employees.Commands.CreateEmployee;
using Domain.Common;
using Domain.Entities.Employees;

namespace Web.Api.Contracts.Employees;

public sealed record EmployeePayComponentRequest(Guid? PayComponentTypeId,
    [property: Description("Invariant decimal string with at most two fractional digits; non-negative decimal(18,2).")]
    string? Amount);

public sealed record EmployeeWriteRequest(string? FullName, string? Email, string? JobTitle, Guid? DepartmentId,
    [property: Description("Required date in yyyy-MM-dd; must not be in the future (UTC).")] string? HireDate,
    [property: Description("Required positive invariant decimal string, at most two fractional digits, within decimal(18,2). Never a JSON number.")]
    string? BaseMonthlySalary,
    [property: Description("Required: Active or Inactive.")] string? Status,
    EmployeePayComponentRequest?[]? PayComponents)
{
    private static readonly Regex MoneyPattern = new(@"^-?[0-9]+(?:\.[0-9]{1,2})?$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    public Result<CreateEmployeeCommand> ToCommand()
    {
        var input = ToInput();
        return input.IsFailure ? Result.Failure<CreateEmployeeCommand>(input.Error) : new CreateEmployeeCommand(input.Value);
    }

    public Result<EmployeeInput> ToInput()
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
        EmployeePayComponentInput[]? Items(EmployeePayComponentRequest?[]? items, string field) => items?.Select((item, index) =>
        {
            if (item?.PayComponentTypeId is null) Invalid($"{field}[{index}].payComponentTypeId", "Select a type.");
            return new EmployeePayComponentInput(item?.PayComponentTypeId ?? Guid.Empty, Money(item?.Amount, $"{field}[{index}].amount"));
        }).ToArray();
        var payComponents = Items(PayComponents, "payComponents");
        return errors.Count > 0 ? Result.Failure<EmployeeInput>(new ValidationError(errors.ToArray())) :
            new EmployeeInput(FullName, Email, JobTitle, DepartmentId ?? Guid.Empty, hireDate, salary, status, payComponents);
    }
}
