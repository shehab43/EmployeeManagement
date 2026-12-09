using Domain.Common;

namespace Domain.Entities.Users;

public static class UserErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "Auth.InvalidCredentials",
        "Invalid email or password.");

    public static readonly Error EmailRequired = new(
        "Auth.EmailRequired",
        "Email is required.",
        ErrorType.Validation);

    public static readonly Error EmailInvalid = new(
        "Auth.EmailInvalid",
        "A valid email is required.",
        ErrorType.Validation);

    public static readonly Error PasswordRequired = new(
        "Auth.PasswordRequired",
        "Password is required.",
        ErrorType.Validation);
}
