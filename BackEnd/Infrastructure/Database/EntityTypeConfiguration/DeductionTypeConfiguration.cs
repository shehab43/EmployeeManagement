using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.EntityTypeConfiguration;

public sealed class DeductionTypeConfiguration : BaseEntityConfiguration<DeductionType>
{
    public override void Configure(EntityTypeBuilder<DeductionType> builder)
    {
        base.Configure(builder);
        builder.ToTable("DeductionTypes", table => table.HasCheckConstraint("CK_DeductionTypes_Fixed",
            "LOWER(LTRIM(RTRIM([Name]))) NOT IN ('income tax', 'social insurance')"));
        builder.Property(type => type.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(type => type.Name).IsUnique();
        builder.HasData(new { Id = Guid.Parse("30000000-0000-0000-0000-000000000001"), Name = "Loan repayment", CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false },
            new { Id = Guid.Parse("30000000-0000-0000-0000-000000000002"), Name = "Other deduction", CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false });
    }
}
