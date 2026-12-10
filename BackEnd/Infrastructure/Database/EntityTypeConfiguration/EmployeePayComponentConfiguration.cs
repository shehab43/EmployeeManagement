using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.EntityTypeConfiguration;

public sealed class EmployeePayComponentConfiguration : BaseEntityConfiguration<EmployeePayComponent>
{
    public override void Configure(EntityTypeBuilder<EmployeePayComponent> builder)
    {
        base.Configure(builder);
        builder.ToTable("EmployeePayComponents", table => table.HasCheckConstraint("CK_EmployeePayComponents_Amount", "[Amount] >= 0"));
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.EmployeeId, item.PayComponentTypeId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(item => item.Employee).WithMany(employee => employee.PayComponents).HasForeignKey(item => item.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.PayComponentType).WithMany().HasForeignKey(item => item.PayComponentTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}
