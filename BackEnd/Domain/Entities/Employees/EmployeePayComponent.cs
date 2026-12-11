namespace Domain.Entities.Employees;

public sealed class EmployeePayComponent : BaseEntity
{
    private EmployeePayComponent() { }
    internal EmployeePayComponent(Guid employeeId, Guid typeId, decimal amount)
    {
        Id = Guid.NewGuid(); EmployeeId = employeeId; PayComponentTypeId = typeId; Amount = amount;
    }
    public Guid EmployeeId { get; private set; }
    public Guid PayComponentTypeId { get; private set; }
    public decimal Amount { get; private set; }
    internal void SetAmount(decimal amount) => Amount = amount;
    public Employee Employee { get; private set; } = null!;
    public PayComponentType PayComponentType { get; private set; } = null!;
}
