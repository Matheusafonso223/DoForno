using DoForno.Api.DTOs;
using DoForno.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Controllers;

[ApiController]
[Route("api/painel")]
public class PainelController(PainelService painelService) : ControllerBase
{
    /// <summary>Consulta os pedidos e os números do painel em uma única resposta.</summary>
    /// <response code="200">Situação atual do painel.</response>
    /// <response code="503">O banco de dados está indisponível.</response>
    [HttpGet]
    [ProducesResponseType<PainelResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PainelResponse>> Obter(CancellationToken cancellationToken)
    {
        return Ok(await painelService.ObterAsync(cancellationToken));
    }
}
