using Application.Abstractions.Authentication;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

internal static class AuthSeedTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Development auth seed provisions only existing samples and is idempotent", SeedIsIdempotent),
        ("Development auth seed rejects missing credentials", MissingCredentials),
        ("Development auth seed rejects conflicting existing roles", ConflictingRoles)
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
