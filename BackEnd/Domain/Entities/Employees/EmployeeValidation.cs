using System.Net.Mail;
using Domain.Common;

namespace Domain.Entities.Employees;

public static class EmployeeValidation
{
    public const decimal MaximumMoney = 9999999999999999.99m;
    public static bool IsMoney(decimal value) => value >= 0m && value <= MaximumMoney
        && decimal.Round(value, 2) == value;

    public static Error[] Validate(EmployeeInput input, DateOnly today)
    {
        List<Error> errors = [];
        void Add(string field, string code, string message) => errors.Add(new(code, message, ErrorType.Validation, field));
        void Text(string? value, string field, int limit)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > limit)
                Add(field, "Employee.InvalidText", $"Enter {field} with 1 to {limit} characters.");
        }
        Text(input.FullName, "fullName", 100);
        Text(input.Email, "email", 256);
        Text(input.JobTitle, "jobTitle", 100);
        if (input.DepartmentId == Guid.Empty) Add("departmentId", "Employee.DepartmentRequired", "Select a department.");
        var email = input.Email?.Trim();
        if (!string.IsNullOrEmpty(email) && (!MailAddress.TryCreate(email, out var address)
            || address.Address != email || !email.Contains('@')))
            Add("email", "Employee.EmailInvalid", "Enter a valid email address.");
        if (input.HireDate == default || input.HireDate > today)
            Add("hireDate", "Employee.HireDateInvalid", "Hire date is required and cannot be in the future (UTC).");
        if (!IsMoney(input.BaseMonthlySalary) || input.BaseMonthlySalary == 0m)
            Add("baseMonthlySalary", "Employee.SalaryInvalid", "Enter a positive salary within decimal(18,2), with at most two decimal places.");
        if (!Enum.IsDefined(input.Status)) Add("status", "Employee.StatusInvalid", "Select Active or Inactive.");
        if (input.PayComponents is null) Add("payComponents", "Employee.ItemsRequired", "Pay components are required; use an empty array for none.");
        void Items(IReadOnlyList<EmployeePayComponentInput>? items, string field)
        {
            if (items is null) return;
            HashSet<Guid> seen = [];
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item is null) { Add($"{field}[{i}]", "Employee.ItemRequired", "An item is required."); continue; }
                if (item.PayComponentTypeId == Guid.Empty) Add($"{field}[{i}].payComponentTypeId", "Employee.TypeRequired", "Select a type.");
                else if (!seen.Add(item.PayComponentTypeId)) Add($"{field}[{i}].payComponentTypeId", "Employee.ItemDuplicate", "Each type may appear only once per employee.");
                if (!IsMoney(item.Amount)) Add($"{field}[{i}].amount", "Employee.AmountInvalid", "Enter a non-negative amount within decimal(18,2), with at most two decimal places.");
            }
        }
        Items(input.PayComponents, "payComponents");
        return errors.ToArray();
    }
}
