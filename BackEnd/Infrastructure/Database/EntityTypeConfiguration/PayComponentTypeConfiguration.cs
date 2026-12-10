using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.EntityTypeConfiguration;

public sealed class PayComponentTypeConfiguration : BaseEntityConfiguration<PayComponentType>
{
    public override void Configure(EntityTypeBuilder<PayComponentType> builder)
    {
        base.Configure(builder);
        builder.ToTable("PayComponentTypes", table =>
        {
            table.HasCheckConstraint("CK_PayComponentTypes_Kind", "[Kind] IN ('Allowance', 'Deduction')");
            table.HasCheckConstraint("CK_PayComponentTypes_Fixed", "LOWER(TRIM([Name])) NOT IN ('income tax', 'social insurance')");
        });
        builder.Property(type => type.Name).IsRequired().HasMaxLength(100);
        builder.Property(type => type.Kind).HasConversion<string>().HasMaxLength(9);
        builder.HasIndex(type => new { type.Kind, type.Name }).IsUnique();
        builder.HasData(
            new { Id = Guid.Parse("40000000-0000-0000-0000-000000000001"), Name = "Transport", Kind = PayComponentKind.Allowance, CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false },
            new { Id = Guid.Parse("40000000-0000-0000-0000-000000000002"), Name = "Housing", Kind = PayComponentKind.Allowance, CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false },
            new { Id = Guid.Parse("40000000-0000-0000-0000-000000000003"), Name = "Loan repayment", Kind = PayComponentKind.Deduction, CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false },
            new { Id = Guid.Parse("40000000-0000-0000-0000-000000000004"), Name = "Other deduction", Kind = PayComponentKind.Deduction, CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false });
    }
}
