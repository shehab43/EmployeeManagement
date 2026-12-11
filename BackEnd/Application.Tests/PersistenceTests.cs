using System.Security.Claims;
using Application.Abstractions.Behaviors;
using Application.Abstractions.Pageination;
using Application.Abstractions.Persistence;
using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Departments;
using Domain.Entities;
using Infrastructure;
using Infrastructure.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

internal static class PersistenceTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Relational: read queries do not track", Reads),
        ("Relational: detached repository deletion persists soft delete", DetachedDelete),
        ("Relational: soft deletion only updates deletion columns", DeleteColumns),
        ("Relational: anonymous updates receive audit timestamps", AnonymousAudit),
        ("Relational: failed command does not leak into next command", FailedCommand),
        ("Relational: rollback reverses an executed SQL update", Rollback),
        ("Relational: tracked updates persist through one command save", TrackedUpdate),
        ("Relational: partial update reuses tracked instance", PartialUpdate),
        ("Relational: tracked delete ignores unrelated pending edits", TrackedDelete),
        ("Relational: anonymous deletion has timestamp and no actor", AnonymousDelete),
        ("Relational: global filter covers unconfigured soft-delete entities", GlobalFilters),
        ("Relational: cancelled write lookup does not track", CancelledLookup),
        ("Relational: synchronous save also intercepts deletion", SyncDelete)
    ];

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static async Task Reads()
    {
        await using var db = await Fixture.Create();
        await db.Repository.GetAllAsync();
        await db.Repository.GetByIdAsync(db.Id);
        await db.Repository.GetFirstOrDefaultAsync(x => x.Id == db.Id, default);
        await db.Repository.GetFirstOrDefaultAsync(x => x.Name == "original@example.com", default);
        await db.Repository.GetAll().ToListAsync();
        await db.Repository.GetAll(x => x.Id == db.Id).ToListAsync();
        Check(!db.Context.ChangeTracker.Entries().Any(), "Read queries tracked entities");
    }

    private static async Task DetachedDelete()
    {
        await using var db = await Fixture.Create();
        var user = (await db.Repository.GetByIdAsync(db.Id))!;
        db.Repository.Delete(user);
        await db.Manager.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        Check(await db.Repository.GetByIdAsync(db.Id) is null, "Deleted record remains visible");
        Check(!await db.Repository.DoesEntityExistAsync(db.Id, default), "Existence check includes deleted record");
        Check(!await db.Repository.AnyAsync(x => x.Id == db.Id, default), "Predicate existence includes deleted record");
        Check((await db.Repository.GetAllAsync()).Count == 0, "List includes deleted record");
        Check(await db.Repository.GetFirstOrDefaultAsync(x => x.Name == "original@example.com", default) is null, "Email lookup includes deleted record");
        var page = await db.Scope.ServiceProvider.GetRequiredService<IPaginationService>()
            .CreateAsync<Department, Guid>(x => x.Id, 10, 1);
        Check(page.Items.Count == 0 && page.PageCount == 0, "Pagination includes deleted record");
        var stored = await db.Context.Departments.IgnoreQueryFilters().SingleAsync();
        Check(stored.IsDeleted && stored.DeletedAt is not null && stored.DeletedBy == db.Actor, "Deletion audit missing");
    }

    private static async Task DeleteColumns()
    {
        await using var db = await Fixture.Create();
        // A detached partial entity must not overwrite the persisted business fields.
        db.Repository.Delete(new Department { Id = db.Id });
        await db.Manager.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var stored = await db.Context.Departments.IgnoreQueryFilters().SingleAsync();
        Check(stored.IsDeleted, "Partial entity was not deleted");
        Check(stored.Name == "original@example.com" && stored.CreatedById == db.Actor.ToString(), "Soft deletion overwrote unrelated columns");
        Check(!db.Probe.SawDeletedState, "Physical DELETE was sent to persistence");
        Check(db.Probe.ModifiedProperties.SetEquals([nameof(Department.IsDeleted), nameof(Department.DeletedAt), nameof(Department.DeletedBy)]), "Deletion marked unrelated columns modified");
    }

    private static async Task AnonymousAudit()
    {
        await using var db = await Fixture.Create();
        db.Accessor.HttpContext = null;
        var user = (await db.Repository.GetByIdAsync(db.Id))!;
        user.Name = "changed@example.com";
        db.Repository.UpdateInclude(user, nameof(Department.Name));
        await db.Manager.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var stored = (await db.Repository.GetByIdAsync(db.Id))!;
        Check(stored.Name == "changed@example.com", "Update was not persisted");
        Check(stored.UpdatedOn is not null, "Anonymous update timestamp missing");
    }

    private static async Task FailedCommand()
    {
        await using var db = await Fixture.Create();
        var behavior = new TransactionBehavior<PersistenceCommand, Result>(db.Manager);
        var response = await behavior.Handle(new(), async () =>
        {
            db.Repository.Delete((await db.Repository.GetByIdAsync(db.Id))!);
            return Result.Failure(Error.NullValue);
        }, default);
        Check(response.IsFailure && !db.Context.ChangeTracker.Entries().Any(), "Failure left pending changes");
        await behavior.Handle(new(), () => Task.FromResult(Result.Success()), default);
        Check(await db.Repository.DoesEntityExistAsync(db.Id, default), "Failed deletion leaked into next command");
        Check(db.Probe.Saves == 1, "Pipeline performed duplicate saves");
    }

    private static async Task Rollback()
    {
        await using var db = await Fixture.Create();
        await using (var transaction = await db.Manager.BeginTransactionAsync())
        {
            db.Repository.Delete((await db.Repository.GetByIdAsync(db.Id))!);
            await db.Manager.SaveChangesAsync();
            Check(await db.Repository.GetByIdAsync(db.Id) is null, "Soft-delete SQL did not execute inside transaction");
            await transaction.RollbackAsync();
        }
        db.Manager.DiscardChanges();
        Check(await db.Repository.DoesEntityExistAsync(db.Id, default), "Rollback did not restore record");
    }

    private sealed record PersistenceCommand : MediatR.IRequest<Result>;

    private static async Task TrackedUpdate()
    {
        await using var db = await Fixture.Create();
        Check(db.Context.ChangeTracker.QueryTrackingBehavior == QueryTrackingBehavior.TrackAll, "Global tracking is disabled");
        var behavior = new TransactionBehavior<PersistenceCommand, Result>(db.Manager);
        await behavior.Handle(new(), async () =>
        {
            var user = (await db.Repository.GetByIdForUpdateAsync(db.Id))!;
            Check(db.Context.Entry(user).State == EntityState.Unchanged, "Write lookup did not track entity");
            user.Name = "tracked@example.com";
            return Result.Success();
        }, default);
        Check(db.Probe.Saves == 1, "Command did not save exactly once");
        db.Context.ChangeTracker.Clear();
        var stored = (await db.Repository.GetByIdAsync(db.Id))!;
        Check(stored.Name == "tracked@example.com", "Tracked update was lost");
        Check(stored.UpdatedOn is not null && stored.UpdatedById == db.Actor.ToString(), "Update audit incorrect");
        Check(stored.CreatedById == db.Actor.ToString(), "Creation audit incorrect");
    }

    private static async Task PartialUpdate()
    {
        await using var db = await Fixture.Create();
        var tracked = (await db.Repository.GetByIdForUpdateAsync(db.Id))!;
        db.Repository.UpdateInclude(new Department { Id = db.Id, Name = "partial@example.com" }, nameof(Department.Name));
        Check(tracked.Name == "partial@example.com" && db.Context.ChangeTracker.Entries<Department>().Count() == 1, "Partial update did not reuse tracked entity");
        await db.Manager.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var stored = (await db.Repository.GetByIdAsync(db.Id))!;
        Check(stored.Name == "partial@example.com" && stored.CreatedById == db.Actor.ToString(), "Partial update overwrote unrelated fields");
    }

    private static async Task TrackedDelete()
    {
        await using var db = await Fixture.Create();
        var tracked = (await db.Repository.GetByIdForUpdateAsync(db.Id))!;
        tracked.Name = "must-not-persist@example.com";
        db.Repository.Delete(new Department { Id = db.Id });
        await db.Manager.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var stored = await db.Context.Departments.IgnoreQueryFilters().SingleAsync();
        Check(stored.IsDeleted && stored.Name == "original@example.com", "Delete saved unrelated edits");
        Check(await db.Repository.GetByIdForUpdateAsync(db.Id) is null, "Write lookup exposes soft-deleted record");
    }

    private static async Task AnonymousDelete()
    {
        await using var db = await Fixture.Create();
        db.Accessor.HttpContext = null;
        db.Repository.Delete(new Department { Id = db.Id });
        await db.Manager.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var stored = await db.Context.Departments.IgnoreQueryFilters().SingleAsync();
        Check(stored.IsDeleted && stored.DeletedAt is not null && stored.DeletedBy is null, "Anonymous deletion audit incorrect");
    }

    private static async Task GlobalFilters()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var context = new AdditionalEntityContext(options);
        await context.Database.EnsureCreatedAsync();
        context.Set<AdditionalEntity>().AddRange(new AdditionalEntity(), new AdditionalEntity { IsDeleted = true });
        await context.SaveChangesAsync();
        Check(await context.Set<AdditionalEntity>().CountAsync() == 1, "Unconfigured entity has no soft-delete filter");
        Check(await context.Set<AdditionalEntity>().IgnoreQueryFilters().CountAsync() == 2, "Test records were not stored");
    }

    private static async Task CancelledLookup()
    {
        await using var db = await Fixture.Create();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        try
        {
            await db.Repository.GetByIdForUpdateAsync(db.Id, cts.Token);
            throw new InvalidOperationException("Cancelled query completed");
        }
        catch (OperationCanceledException) { }
        Check(!db.Context.ChangeTracker.Entries().Any(), "Cancelled query tracked entity");
    }

    private static async Task SyncDelete()
    {
        await using var db = await Fixture.Create();
        db.Repository.Delete(new Department { Id = db.Id });
        db.Context.SaveChanges();
        db.Context.ChangeTracker.Clear();
        Check(await db.Context.Departments.CountAsync() == 0 && await db.Context.Departments.IgnoreQueryFilters().CountAsync() == 1,
            "Synchronous persistence bypassed soft deletion");
    }

    private sealed class AdditionalEntity : BaseEntity;
    private sealed class AdditionalEntityContext(DbContextOptions<ApplicationDbContext> options)
        : ApplicationDbContext(options, new TestHttpContextAccessor())
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AdditionalEntity>().HasKey(x => x.Id);
            base.OnModelCreating(modelBuilder);
        }
    }

    // A plain accessor keeps fixture identity independent of async execution-context flow.
    private sealed class TestHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        private ServiceProvider _provider = null!;
        public AsyncServiceScope Scope { get; private set; }
        public Guid Id { get; } = Guid.NewGuid();
        public Guid Actor { get; } = Guid.NewGuid();
        public TestHttpContextAccessor Accessor { get; } = new();
        public Probe Probe { get; } = new();
        public ApplicationDbContext Context => Scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        public IDepartmentRepository Repository => Scope.ServiceProvider.GetRequiredService<IDepartmentRepository>();
        public ITransactionManager Manager => Scope.ServiceProvider.GetRequiredService<ITransactionManager>();

        public static async Task<Fixture> Create()
        {
            var fixture = new Fixture();
            await fixture._connection.OpenAsync();
            fixture.Accessor.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, fixture.Actor.ToString())], "test"))
            };
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddInfrastructure(new ConfigurationBuilder().Build());
            services.AddSingleton<IHttpContextAccessor>(fixture.Accessor);
            services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(fixture._connection).AddInterceptors(fixture.Probe).Options);
            fixture._provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            fixture.Scope = fixture._provider.CreateAsyncScope();
            await fixture.Context.Database.EnsureCreatedAsync();
            await fixture.Repository.AddAsync(new Department { Id = fixture.Id, Name = "original@example.com" });
            await fixture.Manager.SaveChangesAsync();
            fixture.Context.ChangeTracker.Clear();
            fixture.Probe.ModifiedProperties.Clear();
            fixture.Probe.Saves = 0;
            return fixture;
        }

        public async ValueTask DisposeAsync()
        {
            await Scope.DisposeAsync();
            await _provider.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class Probe : SaveChangesInterceptor
    {
        public HashSet<string> ModifiedProperties { get; } = [];
        public bool SawDeletedState;
        public int Saves;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Saves++;
            foreach (var entry in eventData.Context!.ChangeTracker.Entries())
            {
                SawDeletedState |= entry.State == EntityState.Deleted;
                foreach (var property in entry.Properties.Where(p => p.IsModified)) ModifiedProperties.Add(property.Metadata.Name);
            }
            return ValueTask.FromResult(result);
        }
    }
}
