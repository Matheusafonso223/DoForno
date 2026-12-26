using System.Security.Claims;
using DoForno.Api.DTOs;
using DoForno.Api.Seguranca;
using DoForno.Api.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoForno.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService authService, IAntiforgery antiforgery) : ControllerBase
{
    /// <summary>Informa se há uma sessão ativa e fornece o token CSRF.</summary>
    /// <remarks>Chame antes do login e novamente depois dele, porque o token muda.</remarks>
    /// <response code="200">Situação da sessão.</response>
    [HttpGet("sessao")]
    [AllowAnonymous]
    [ProducesResponseType<SessaoResponse>(StatusCodes.Status200OK)]
    public ActionResult<SessaoResponse> Sessao()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new SessaoResponse(
            User.Identity?.IsAuthenticated ?? false,
            User.FindFirstValue(ClaimTypes.Email),
            tokens.RequestToken!));
    }

    /// <summary>Entra no painel e recebe o cookie de sessão.</summary>
    /// <remarks>Não existe cadastro público. Contas são criadas somente no servidor.</remarks>
    /// <response code="204">Sessão iniciada.</response>
    /// <response code="400">Dados inválidos ou token CSRF ausente.</response>
    /// <response code="401">E-mail ou senha inválidos, ou acesso bloqueado por tentativas.</response>
    /// <response code="429">Muitas tentativas deste endereço. Aguarde um minuto.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(SegurancaExtensions.LimiteDeLogin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        return await authService.EntrarAsync(request.Email, request.Senha)
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "E-mail ou senha inválidos. Depois de 5 erros, o acesso fica bloqueado por 10 minutos.");
    }

    /// <summary>Encerra a sessão neste navegador.</summary>
    /// <response code="204">Sessão encerrada.</response>
    /// <response code="401">Não havia sessão ativa.</response>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await authService.SairAsync();
        return NoContent();
    }
}
