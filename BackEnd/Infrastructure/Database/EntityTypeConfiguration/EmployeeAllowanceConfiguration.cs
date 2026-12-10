using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.EntityTypeConfiguration;

public sealed class EmployeeAllowanceConfiguration : BaseEntityConfiguration<EmployeeAllowance>
{
    public override void Configure(EntityTypeBuilder<EmployeeAllowance> builder)
    {
        base.Configure(builder);
        builder.ToTable("EmployeeAllowances", table => table.HasCheckConstraint("CK_EmployeeAllowances_Amount", "[Amount] >= 0"));
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.EmployeeId, item.AllowanceTypeId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(item => item.Employee).WithMany(employee => employee.Allowances).HasForeignKey(item => item.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.AllowanceType).WithMany().HasForeignKey(item => item.AllowanceTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}
