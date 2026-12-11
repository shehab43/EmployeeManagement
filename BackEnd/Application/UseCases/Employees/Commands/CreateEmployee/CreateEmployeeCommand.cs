using Domain.Common;
using Domain.Entities.Employees;
using MediatR;

namespace Application.UseCases.Employees.Commands.CreateEmployee;

public sealed record CreateEmployeeCommand(EmployeeInput Input) : IRequest<Result<EmployeeDetail>>;
