using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Commands.UpdateEmployee;

public sealed record UpdateEmployeeCommand(Guid Id, EmployeeInput Input) : IRequest<Result<EmployeeDetail>>;
