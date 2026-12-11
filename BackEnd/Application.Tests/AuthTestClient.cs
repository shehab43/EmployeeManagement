using System.Net.Http.Headers;
using Application.Abstractions.Authentication;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

internal static class AuthTestClient
{
    public static async Task AsHr(WebApplication app, HttpClient client)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var omar = await context.Employees.SingleAsync(employee => employee.Email == "omar.hassan@example.test");
        if (omar.PasswordHash is null)
        {
            var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Guid.NewGuid().ToString());
            omar.ProvisionCredentials(hash, EmployeeRole.HR);
            await context.SaveChangesAsync();
        }
        var token = scope.ServiceProvider.GetRequiredService<ITokenProvider>()
            .CreateAccessToken(omar.Id, omar.Email, omar.Role.ToString());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
    }
}
