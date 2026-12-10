using Domain.Common;
using MediatR;

namespace Application.UseCases.Employees.Commands.DeleteEmployee;

public sealed record DeleteEmployeeCommand(Guid Id) : IRequest<Result>;
