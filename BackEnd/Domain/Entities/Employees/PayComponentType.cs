namespace Domain.Entities.Employees;

public enum PayComponentKind { Allowance, Deduction }

public sealed class PayComponentType : BaseEntity
{
    private PayComponentType() { }
    public PayComponentType(Guid id, string name, PayComponentKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (id == Guid.Empty || name.Trim().Length > 100 || !Enum.IsDefined(kind) || IsCalculated(name))
            throw new ArgumentException("Invalid fixed pay component type.");
        Id = id;
        Name = name.Trim();
        Kind = kind;
    }
    public string Name { get; private set; } = string.Empty;
    public PayComponentKind Kind { get; private set; }
    public static bool IsCalculated(string name) => name.Trim().Equals("Income tax", StringComparison.OrdinalIgnoreCase)
        || name.Trim().Equals("Social insurance", StringComparison.OrdinalIgnoreCase);
}
