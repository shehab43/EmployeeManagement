using System.Net.Mail;
using Domain.Common;

namespace Domain.Entities.Employees;

public static class EmployeeValidation
{
    public const decimal MaximumMoney = 9999999999999999.99m;
    public static bool IsMoney(decimal value) => value >= 0m && value <= MaximumMoney
        && decimal.Round(value, 2) == value;
    public static bool IsEmail(string? value)
    {
        var email = value?.Trim();
        return !string.IsNullOrEmpty(email) && MailAddress.TryCreate(email, out var address)
            && address.Address == email && email.Contains('@');
    }

    public static Error[] Validate(EmployeeInput? input, DateOnly today)
    {
        if (input is null) return [EmployeeErrors.InputRequired];
        List<Error> errors = [];
        void Add(Error error, string? field = null) => errors.Add(field is null ? error : EmployeeErrors.At(error, field));
        void Text(string? value, string field, int limit)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > limit)
                Add(EmployeeErrors.InvalidText(field, limit));
        }
        Text(input.FullName, "fullName", 100);
        Text(input.Email, "email", 256);
        Text(input.JobTitle, "jobTitle", 100);
        if (input.DepartmentId == Guid.Empty) Add(EmployeeErrors.DepartmentRequired);
        var email = input.Email?.Trim();
        if (!string.IsNullOrEmpty(email) && !IsEmail(email)) Add(EmployeeErrors.EmailInvalid);
        if (input.HireDate == default || input.HireDate > today)
            Add(EmployeeErrors.HireDateInvalid);
        if (!IsMoney(input.BaseMonthlySalary) || input.BaseMonthlySalary == 0m)
            Add(EmployeeErrors.SalaryInvalid);
        if (!Enum.IsDefined(input.Status)) Add(EmployeeErrors.StatusInvalid);
        if (input.PayComponents is null) Add(EmployeeErrors.ItemsRequired);
        void Items(IReadOnlyList<EmployeePayComponentInput>? items, string field)
        {
            if (items is null) return;
            HashSet<Guid> seen = [];
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item is null) { Add(EmployeeErrors.ItemRequired, $"{field}[{i}]"); continue; }
                if (item.PayComponentTypeId == Guid.Empty) Add(EmployeeErrors.TypeRequired, $"{field}[{i}].payComponentTypeId");
                else if (!seen.Add(item.PayComponentTypeId)) Add(EmployeeErrors.DuplicateType, $"{field}[{i}].payComponentTypeId");
                if (!IsMoney(item.Amount)) Add(EmployeeErrors.AmountInvalid, $"{field}[{i}].amount");
            }
        }
        Items(input.PayComponents, "payComponents");
        return errors.ToArray();
    }
}
