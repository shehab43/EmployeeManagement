using Domain.Entities;
using Domain.Entities.Employees;
using Domain.Entities.Users;
using Infrastructure.Excetension;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Infrastructure.Database
{
    public class ApplicationDbContext : DbContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            IHttpContextAccessor httpContextAccessor)
            : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }
   

        public DbSet<User> Users { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<PayComponentType> PayComponentTypes { get; set; }
        public DbSet<EmployeePayComponent> EmployeePayComponents { get; set; }
        public DbSet<Domain.Entities.Departments.Department> Departments { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
            if (Database.IsSqlServer())
            {
                modelBuilder.Entity<Employee>().Property(employee => employee.Email)
                    .UseCollation("Latin1_General_100_CI_AS");
                modelBuilder.Entity<Domain.Entities.Departments.Department>().Property(department => department.Name)
                    .UseCollation("Latin1_General_100_CI_AS");
            }
            if (Database.IsSqlServer())
                modelBuilder.Entity<PayComponentType>().Property(type => type.Name).UseCollation("Latin1_General_100_CI_AS");
            else if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            {
                modelBuilder.Entity<Employee>().Property(employee => employee.Email).UseCollation("NOCASE");
                modelBuilder.Entity<PayComponentType>().Property(type => type.Name).UseCollation("NOCASE");
                modelBuilder.Entity<Domain.Entities.Departments.Department>().Property(department => department.Name).UseCollation("NOCASE");
            }
            foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                .Where(type => type.BaseType is null && typeof(BaseEntity).IsAssignableFrom(type.ClrType)))
            {
                var entity = Expression.Parameter(entityType.ClrType, "entity");
                var filter = Expression.Lambda(
                    Expression.Not(Expression.Property(entity, nameof(BaseEntity.IsDeleted))), entity);
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter("SoftDelete", filter);
            }

            base.OnModelCreating(modelBuilder);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            SaveChangesAsync(true, cancellationToken);

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplyAuditAndSoftDelete();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        public override int SaveChanges() => SaveChanges(true);

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyAuditAndSoftDelete();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        private void ApplyAuditAndSoftDelete()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var currentUserId = user?.Identity?.IsAuthenticated == true ? user.GetUserId() : null;
            var now = DateTime.UtcNow;
            var entries = ChangeTracker.Entries<BaseEntity>();

            foreach (var entityentry in entries)
            {
                if (entityentry.State == EntityState.Added)
                {
                    entityentry.Entity.CreatedById = currentUserId ?? string.Empty;
                    entityentry.Entity.CreatedOn = now;
                }
                else if (entityentry.State == EntityState.Modified)
                {
                    entityentry.Entity.UpdatedById = currentUserId;
                    entityentry.Entity.UpdatedOn = now;
                }
                else if (entityentry.State == EntityState.Deleted)
                {
                    // Reset EF's deletion state before marking only deletion fields.
                    // Detached stubs must not overwrite unrelated database columns.
                    entityentry.CurrentValues.SetValues(entityentry.OriginalValues);
                    entityentry.State = EntityState.Unchanged;
                    entityentry.Property(x => x.IsDeleted).CurrentValue = true;
                    entityentry.Property(x => x.DeletedAt).CurrentValue = now;
                    entityentry.Property(x => x.DeletedBy).CurrentValue = Guid.TryParse(currentUserId, out var deletedById)
                        ? deletedById
                        : null;
                    entityentry.Property(x => x.IsDeleted).IsModified = true;
                    entityentry.Property(x => x.DeletedAt).IsModified = true;
                    entityentry.Property(x => x.DeletedBy).IsModified = true;
                }
            }

        }
    }
}
