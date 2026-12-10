using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Web.Api.Contracts.Employees;
using System.Globalization;

internal static class EmployeeCreateTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Employee item schema provides seeded reusable catalogs and constrained relationships", Schema),
        ("Employee money input parses directly to decimal and rejects invalid transport", MoneyInput)
    ];

    private static async Task Schema()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        var allowances = await context.Set<AllowanceType>().OrderBy(type => type.Name).ToListAsync();
        var deductions = await context.Set<DeductionType>().OrderBy(type => type.Name).ToListAsync();
        Check(allowances.Select(type => type.Name).SequenceEqual(new[] { "Housing", "Transport" }));
        Check(deductions.Select(type => type.Name).SequenceEqual(new[] { "Loan repayment", "Other deduction" }));
        var model = context.Model.FindEntityType(typeof(EmployeeAllowance))!;
        Check(model.FindProperty("Amount")!.GetPrecision() == 18 && model.FindProperty("Amount")!.GetScale() == 2);
        Check(model.GetIndexes().Any(index => index.IsUnique && index.GetFilter() == "[IsDeleted] = 0"));
        Check(model.GetForeignKeys().All(key => key.DeleteBehavior == DeleteBehavior.Restrict));
    }

    private static void Check(bool condition) { if (!condition) throw new InvalidOperationException("Employee creation contract failed."); }

    private static Task MoneyInput()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var request = new EmployeeWriteRequest("Alex", "alex@example.test", "Engineer", "Engineering",
                "2020-01-01", "9999999999999999.99", "Active", [], []);
            Check(request.ToCommand().Value.Input.BaseMonthlySalary == 9999999999999999.99m);
            foreach (var invalid in new[] { "1.001", "1e3", "1,000.00", "NaN", "", "100000000000000000000000000000" })
                Check((request with { BaseMonthlySalary = invalid }).ToCommand().IsFailure);
            Check((request with { HireDate = "01/01/2020" }).ToCommand().IsFailure);
            Check((request with { Status = "0" }).ToCommand().IsFailure);
            Check((request with { Status = null }).ToCommand().IsFailure);
        }
        finally { CultureInfo.CurrentCulture = culture; }
        return Task.CompletedTask;
    }
}
