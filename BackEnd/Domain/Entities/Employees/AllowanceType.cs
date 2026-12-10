namespace Domain.Entities.Employees;

public sealed class AllowanceType : BaseEntity
{
    private AllowanceType() { }
    public AllowanceType(Guid id, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (id == Guid.Empty || name.Trim().Length > 100) throw new ArgumentException("Invalid allowance type.");
        Id = id;
        Name = name.Trim();
    }
    public string Name { get; private set; } = string.Empty;
}
