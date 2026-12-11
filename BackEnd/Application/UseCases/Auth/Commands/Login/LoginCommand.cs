using Domain.Common;
using MediatR;

namespace Application.UseCases.Auth.Commands.Login;

public sealed record LoginCommand(string? Email, string? Password) : IRequest<Result<LoginResponse>>;
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, Guid EmployeeId, string Role);
