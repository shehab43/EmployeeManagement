using Application.UseCases.Employees.Queries.GetPayComponentTypes;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[ApiController]
[Authorize(Policy = "HR")]
[Route("pay-component-types")]
public sealed class PayComponentTypesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PayComponentTypeDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPayComponentTypesQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails();
    }
}
