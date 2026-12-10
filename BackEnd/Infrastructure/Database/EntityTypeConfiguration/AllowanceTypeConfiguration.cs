using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.EntityTypeConfiguration;

public sealed class AllowanceTypeConfiguration : BaseEntityConfiguration<AllowanceType>
{
    public override void Configure(EntityTypeBuilder<AllowanceType> builder)
    {
        base.Configure(builder);
        builder.ToTable("AllowanceTypes");
        builder.Property(type => type.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(type => type.Name).IsUnique();
        builder.HasData(new { Id = Guid.Parse("20000000-0000-0000-0000-000000000001"), Name = "Transport", CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false },
            new { Id = Guid.Parse("20000000-0000-0000-0000-000000000002"), Name = "Housing", CreatedOn = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc), CreatedById = "", IsDeleted = false });
    }
}
