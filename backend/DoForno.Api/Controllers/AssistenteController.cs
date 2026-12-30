using DoForno.Api.DTOs;
using DoForno.Api.Seguranca;
using DoForno.Api.Services.Assistente;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoForno.Api.Controllers;

/// <summary>Conversa com o Xau, o assistente dos clientes.</summary>
[ApiController]
[Route("api/assistente")]
public class AssistenteController(AssistenteService assistente) : ControllerBase
{
    /// <summary>Envia uma mensagem ao Xau e recebe texto, pizzas e botões rápidos.</summary>
    /// <remarks>
    /// Público e somente leitura: não cria pedidos nem guarda a conversa. Para manter o
    /// contexto, devolva em cada mensagem o campo contexto da resposta anterior.
    /// </remarks>
    /// <response code="200">Resposta do assistente.</response>
    /// <response code="400">Mensagem vazia, longa demais ou contexto inválido.</response>
    /// <response code="429">Muitas mensagens deste endereço. Aguarde um minuto.</response>
    /// <response code="503">O banco de dados está indisponível.</response>
    [HttpPost("mensagem")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken] // Não usa a sessão nem altera dados, então não há o que forjar.
    [EnableRateLimiting(SegurancaExtensions.LimiteDoAssistente)]
    [RequestSizeLimit(16 * 1024)]
    [ProducesResponseType<RespostaAssistente>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RespostaAssistente>> Mensagem(MensagemRequest request, CancellationToken cancellationToken)
        => Ok(await assistente.ResponderAsync(request, cancellationToken));
}
