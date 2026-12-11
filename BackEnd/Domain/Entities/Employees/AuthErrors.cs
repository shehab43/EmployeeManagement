using Domain.Common;

namespace Domain.Entities.Employees;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password.");
    public static readonly Error EmailRequired = new("Auth.EmailRequired", "Email is required.", ErrorType.Validation, "email");
    public static readonly Error EmailInvalid = new("Auth.EmailInvalid", "A valid email is required.", ErrorType.Validation, "email");
    public static readonly Error PasswordRequired = new("Auth.PasswordRequired", "Password is required.", ErrorType.Validation, "password");
    public static readonly Error Unauthorized = Error.Unauthorized("Auth.Unauthorized", "Authentication is required.");
    public static readonly Error Forbidden = Error.Forbidden("Auth.Forbidden", "Access is denied.");
}
