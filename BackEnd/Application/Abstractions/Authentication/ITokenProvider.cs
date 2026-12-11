namespace Application.Abstractions.Authentication;

public interface ITokenProvider
{
    IssuedAccessToken CreateAccessToken(Guid employeeId, string email, string role);
}

public sealed record IssuedAccessToken(string Value, DateTimeOffset ExpiresAt);
