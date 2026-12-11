using Application.Abstractions.Authentication;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

internal static class AuthSeedTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Development auth seed provisions only existing samples and is idempotent", SeedIsIdempotent),
        ("Development auth seed rejects missing credentials", MissingCredentials),
        ("Development auth seed rejects conflicting existing roles", ConflictingRoles),
        ("Employee inserts preserve default Employee and explicitly provisioned HR roles", RolesOnInsert)
    ];

    private static async Task SeedIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var context = new ApplicationDbContext(options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        await EmployeeSeed.SeedAsync(context);
        var hasher = new TestHasher();
        var first = Guid.NewGuid().ToString();
        var second = Guid.NewGuid().ToString();
        await AuthSeed.SeedAsync(context, hasher, first, second);
        var omar = await context.Employees.SingleAsync(employee => employee.Email == "omar.hassan@example.test");
        var alice = await context.Employees.SingleAsync(employee => employee.Email == "alice.morgan@example.test");
        if (omar.Role != EmployeeRole.HR || alice.Role != EmployeeRole.Employee || omar.PasswordHash != first || alice.PasswordHash != second)
            throw new InvalidOperationException("Roles or hashes were not provisioned.");
        await AuthSeed.SeedAsync(context, hasher, Guid.NewGuid().ToString(), Guid.NewGuid().ToString());
        if (omar.PasswordHash != first || alice.PasswordHash != second || await context.Employees.CountAsync() != 3)
            throw new InvalidOperationException("Seed changed existing credentials or added employees.");
    }

    private static async Task MissingCredentials()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var context = new ApplicationDbContext(options, new HttpContextAccessor());
        try { await AuthSeed.SeedAsync(context, new TestHasher(), null, null); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException("Missing seed credentials were accepted.");
    }

    private static async Task RolesOnInsert()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection)
                .ConfigureWarnings(warnings => warnings.Throw(RelationalEventId.BoolWithDefaultWarning)).Options,
            new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        await VerifyInsertedRoles(context);
    }

    public static async Task<int> SqlRoleAcceptance()
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("Explicit demo database connection required.");
        var target = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection);
        if (target.DataSource != "localhost" || target.InitialCatalog != "EmployeeManagementDemo")
            throw new InvalidOperationException("Only the documented local demo database is allowed.");
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connection).ConfigureWarnings(warnings => warnings.Throw(RelationalEventId.BoolWithDefaultWarning)).Options,
            new HttpContextAccessor());
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            await VerifyInsertedRoles(context);
            Console.WriteLine("PASS SQL Server: new Employee defaults and explicit HR insertion survive reload; no warning 20601 (rolled back)");
        }
        finally { await transaction.RollbackAsync(); }
        return 0;
    }

    private static async Task VerifyInsertedRoles(ApplicationDbContext context)
    {
        var department = new Domain.Entities.Departments.Department { Id = Guid.NewGuid(), Name = "Role fixture" };
        context.Departments.Add(department);
        Employee New(string email) => Employee.Create(new("Role fixture", email, "Engineer", department.Id,
            new(2024, 1, 1), 10000m, EmployeeStatus.Active, []), new(2026, 12, 11)).Value;
        var ordinary = New("ordinary@example.test");
        var hr = New("hr@example.test");
        hr.ProvisionCredentials("fixture-hash", EmployeeRole.HR);
        context.Employees.AddRange(ordinary, hr);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var saved = await context.Employees.Where(employee => employee.Id == ordinary.Id || employee.Id == hr.Id).ToArrayAsync();
        if (saved.Single(employee => employee.Id == ordinary.Id).Role != EmployeeRole.Employee
            || saved.Single(employee => employee.Id == ordinary.Id).PasswordHash is not null
            || saved.Single(employee => employee.Id == hr.Id).Role != EmployeeRole.HR)
            throw new InvalidOperationException("Database default overwrote explicitly assigned HR or Employee default.");
    }

    private static async Task ConflictingRoles()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        await EmployeeSeed.SeedAsync(context);
        var omar = await context.Employees.SingleAsync(employee => employee.Email == "omar.hassan@example.test");
        omar.ProvisionCredentials("existing-hash", EmployeeRole.Employee);
        await context.SaveChangesAsync();
        try { await AuthSeed.SeedAsync(context, new TestHasher(), "omar-new", "alice-new"); }
        catch (InvalidOperationException)
        {
            var alice = await context.Employees.SingleAsync(employee => employee.Email == "alice.morgan@example.test");
            if (omar.PasswordHash == "existing-hash" && omar.Role == EmployeeRole.Employee && alice.PasswordHash is null) return;
            throw new InvalidOperationException("Conflicting seed changed credentials.");
        }
        throw new InvalidOperationException("Conflicting seed role was accepted.");
    }

    private sealed class TestHasher : IPasswordHasher
    {
        public string Hash(string password) => password;
        public bool Verify(string password, string passwordHash) => password == passwordHash;
    }
}
