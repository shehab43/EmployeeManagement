using Application.UseCases.Employees.Queries.GetEmployees;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Web.Api.Contracts.Employees;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[ApiController]
[Route("employees")]
public sealed class EmployeesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<EmployeePageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetEmployeesQuery(pageNumber, pageSize, search), cancellationToken);
        return result.IsSuccess ? Ok(EmployeePageResponse.From(result.Value)) : result.ToProblemDetails();
    }
}
