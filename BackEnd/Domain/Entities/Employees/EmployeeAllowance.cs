namespace Domain.Entities.Employees;

public sealed class EmployeeAllowance : BaseEntity
{
    private EmployeeAllowance() { }
    internal EmployeeAllowance(Guid employeeId, Guid typeId, decimal amount)
    {
        Id = Guid.NewGuid(); EmployeeId = employeeId; AllowanceTypeId = typeId; Amount = amount;
    }
    public Guid EmployeeId { get; private set; }
    public Guid AllowanceTypeId { get; private set; }
    public decimal Amount { get; private set; }
    public Employee Employee { get; private set; } = null!;
    public AllowanceType AllowanceType { get; private set; } = null!;
}
