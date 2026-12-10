using Application.UseCases.Employees.Queries.GetItemTypes;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[ApiController]
public sealed class EmployeeItemTypesController(ISender sender) : ControllerBase
{
    [HttpGet("allowance-types")]
    [ProducesResponseType<IReadOnlyList<ItemType>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Allowances(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAllowanceTypesQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails();
    }
    [HttpGet("deduction-types")]
    [ProducesResponseType<IReadOnlyList<ItemType>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Deductions(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDeductionTypesQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails();
    }
}
