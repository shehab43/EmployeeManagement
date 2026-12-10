namespace Domain.Entities.Employees;

public sealed class DeductionType : BaseEntity
{
    private DeductionType() { }
    public DeductionType(Guid id, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (id == Guid.Empty || name.Trim().Length > 100 || IsCalculated(name))
            throw new ArgumentException("Invalid fixed deduction type.");
        Id = id;
        Name = name.Trim();
    }
    public string Name { get; private set; } = string.Empty;
    public static bool IsCalculated(string name) => name.Trim().Equals("Income tax", StringComparison.OrdinalIgnoreCase)
        || name.Trim().Equals("Social insurance", StringComparison.OrdinalIgnoreCase);
}
