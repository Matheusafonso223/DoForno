using DoForno.Api.DTOs;
using DoForno.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Controllers;

[ApiController]
[Route("api/indicadores")]
public class IndicadoresController(IndicadorService indicadorService) : ControllerBase
{
    /// <summary>Consulta os números do painel: pedidos por status e faturamento.</summary>
    /// <response code="200">Indicadores calculados.</response>
    /// <response code="503">O banco de dados está indisponível.</response>
    [HttpGet]
    [ProducesResponseType<IndicadoresResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IndicadoresResponse>> Obter(CancellationToken cancellationToken)
    {
        return Ok(await indicadorService.ObterAsync(cancellationToken));
    }
}
