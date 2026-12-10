namespace Domain.Entities.Employees;

public sealed class EmployeeDeduction : BaseEntity
{
    private EmployeeDeduction() { }
    internal EmployeeDeduction(Guid employeeId, Guid typeId, decimal amount)
    {
        Id = Guid.NewGuid(); EmployeeId = employeeId; DeductionTypeId = typeId; Amount = amount;
    }
    public Guid EmployeeId { get; private set; }
    public Guid DeductionTypeId { get; private set; }
    public decimal Amount { get; private set; }
    public Employee Employee { get; private set; } = null!;
    public DeductionType DeductionType { get; private set; } = null!;
}
