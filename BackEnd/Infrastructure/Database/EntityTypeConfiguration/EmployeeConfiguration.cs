using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.EntityTypeConfiguration;

public sealed class EmployeeConfiguration : BaseEntityConfiguration<Employee>
{
    public override void Configure(EntityTypeBuilder<Employee> builder)
    {
        base.Configure(builder);
        builder.ToTable("Employees", table =>
        {
            table.HasCheckConstraint("CK_Employees_Salary", "[BaseMonthlySalary] > 0");
            table.HasCheckConstraint("CK_Employees_Status", "[Status] IN ('Active', 'Inactive')");
        });
        builder.Property(employee => employee.FullName).IsRequired().HasMaxLength(100);
        builder.Property(employee => employee.Email).IsRequired().HasMaxLength(256);
        builder.HasIndex(employee => employee.Email).IsUnique();
        builder.Property(employee => employee.JobTitle).IsRequired().HasMaxLength(100);
        builder.HasOne(employee => employee.Department).WithMany()
            .HasForeignKey(employee => employee.DepartmentId).IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.Property(employee => employee.HireDate).HasColumnType("date");
        builder.Property(employee => employee.BaseMonthlySalary).HasPrecision(18, 2);
        builder.Property(employee => employee.Status).HasConversion<string>().HasMaxLength(8);
        builder.Property(employee => employee.Role).HasConversion<string>().HasMaxLength(20)
            .HasDefaultValue(EmployeeRole.Employee).HasSentinel(EmployeeRole.Employee).IsRequired();
        builder.Property(employee => employee.PasswordHash).HasMaxLength(512);
    }
}
