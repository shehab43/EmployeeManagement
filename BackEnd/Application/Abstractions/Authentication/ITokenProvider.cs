namespace Application.Abstractions.Authentication;

public interface ITokenProvider
{
    string CreateAccessToken(Guid userId, string email, string role);
}
