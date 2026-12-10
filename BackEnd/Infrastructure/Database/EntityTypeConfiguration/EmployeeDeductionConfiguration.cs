using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.EntityTypeConfiguration;

public sealed class EmployeeDeductionConfiguration : BaseEntityConfiguration<EmployeeDeduction>
{
    public override void Configure(EntityTypeBuilder<EmployeeDeduction> builder)
    {
        base.Configure(builder);
        builder.ToTable("EmployeeDeductions", table => table.HasCheckConstraint("CK_EmployeeDeductions_Amount", "[Amount] >= 0"));
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.EmployeeId, item.DeductionTypeId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(item => item.Employee).WithMany(employee => employee.Deductions).HasForeignKey(item => item.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.DeductionType).WithMany().HasForeignKey(item => item.DeductionTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}
