using Application.UseCases.Employees.Queries.GetEmployees;
using Application.UseCases.Employees.Queries.GetEmployeeById;
using Application.UseCases.Employees.Commands.UpdateEmployee;
using Application.UseCases.Employees.Commands.DeleteEmployee;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Web.Api.Contracts.Employees;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[ApiController]
[Route("employees")]
public sealed class EmployeesController(ISender sender) : ControllerBase
{
    [HttpGet("{id}/payslip")]
    [Authorize(Policy = "PayslipAccess")]
    [ProducesResponseType<EmployeePayslipResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetPayslip(Guid id,
        [FromQuery, System.ComponentModel.Description("Required payroll month in strict yyyy-MM format; year 0001–9999.")] string? month,
        CancellationToken cancellationToken)
    {
        var parsed = new EmployeePayslipRequest(month).ToQuery(id);
        if (parsed.IsFailure) return parsed.ToProblemDetails();
        var result = await sender.Send(parsed.Value, cancellationToken);
        return result.IsSuccess ? Ok(EmployeePayslipResponse.From(result.Value)) : result.ToProblemDetails();
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "HR")]
    [ProducesResponseType<EmployeeDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, EmployeeWriteRequest request, CancellationToken cancellationToken)
    {
        var parsed = request.ToInput();
        if (parsed.IsFailure) return parsed.ToProblemDetails();
        var result = await sender.Send(new UpdateEmployeeCommand(id, parsed.Value), cancellationToken);
        return result.IsSuccess ? Ok(EmployeeDetailResponse.From(result.Value)) : result.ToProblemDetails();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "HR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteEmployeeCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblemDetails();
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "HR")]
    [ProducesResponseType<EmployeeDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetEmployeeByIdQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(EmployeeDetailResponse.From(result.Value)) : result.ToProblemDetails();
    }

    [HttpPost]
    [Authorize(Policy = "HR")]
    [ProducesResponseType<EmployeeDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(EmployeeWriteRequest request, CancellationToken cancellationToken)
    {
        var parsed = request.ToCommand();
        if (parsed.IsFailure) return parsed.ToProblemDetails();
        var result = await sender.Send(parsed.Value, cancellationToken);
        return result.IsSuccess ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, EmployeeDetailResponse.From(result.Value))
            : result.ToProblemDetails();
    }

    [HttpGet]
    [Authorize(Policy = "HR")]
    [ProducesResponseType<EmployeePageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetEmployeesQuery(pageNumber, pageSize, search), cancellationToken);
        return result.IsSuccess ? Ok(EmployeePageResponse.From(result.Value)) : result.ToProblemDetails();
    }
}
