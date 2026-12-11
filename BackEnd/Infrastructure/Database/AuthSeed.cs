using Application.Abstractions.Authentication;
using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public static class AuthSeed
{
    private static readonly Guid OmarId = Guid.Parse("10000000-0000-0000-0000-000000000002");
    private static readonly Guid AliceId = Guid.Parse("10000000-0000-0000-0000-000000000001");

    public static async Task SeedAsync(ApplicationDbContext context, IPasswordHasher hasher,
        string? omarPassword, string? alicePassword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(omarPassword) || string.IsNullOrWhiteSpace(alicePassword))
            throw new InvalidOperationException("Authentication seeding requires both Development passwords.");

        var omar = await context.Employees.SingleOrDefaultAsync(employee => employee.Id == OmarId, cancellationToken);
        var alice = await context.Employees.SingleOrDefaultAsync(employee => employee.Id == AliceId, cancellationToken);
        if (omar is null || alice is null || omar.Status != EmployeeStatus.Active || alice.Status != EmployeeStatus.Active)
            throw new InvalidOperationException("Authentication seeding requires active Omar and Alice sample employees.");
        if (omar.PasswordHash is not null && omar.Role != EmployeeRole.HR || alice.Role != EmployeeRole.Employee)
            throw new InvalidOperationException("Authentication seed roles conflict with existing employee credentials.");

        if (omar.PasswordHash is null) omar.ProvisionCredentials(hasher.Hash(omarPassword), EmployeeRole.HR);
        if (alice.PasswordHash is null) alice.ProvisionCredentials(hasher.Hash(alicePassword), EmployeeRole.Employee);
        await context.SaveChangesAsync(cancellationToken);
    }
}
