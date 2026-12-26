using DoForno.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    /// <summary>Informa se a API está no ar. Não verifica o banco de dados.</summary>
    [HttpGet]
    [AllowAnonymous]
    public ActionResult<HealthResponse> Get()
    {
        return Ok(new HealthResponse("ok", "DoForno.Api", DateTimeOffset.UtcNow));
    }
}
