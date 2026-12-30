using DoForno.Api.DTOs;
using DoForno.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Controllers;

/// <summary>Cadastro de promoções. Exige administrador, como todo endpoint sem [AllowAnonymous].</summary>
[ApiController]
[Route("api/promocoes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
public class PromocoesController(PromocaoService promocaoService) : ControllerBase
{
    /// <summary>Lista todas as promoções, inclusive as desativadas e encerradas.</summary>
    /// <response code="200">Promoções encontradas. A lista pode estar vazia.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PromocaoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PromocaoResponse>>> Listar(CancellationToken cancellationToken) =>
        Ok(await promocaoService.ListarAsync(cancellationToken));

    /// <summary>Consulta uma promoção.</summary>
    /// <response code="200">Promoção encontrada.</response>
    /// <response code="404">Promoção não encontrada.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<PromocaoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PromocaoResponse>> Obter(int id, CancellationToken cancellationToken) =>
        ResponderOu404(await promocaoService.ObterAsync(id, cancellationToken));

    /// <summary>Cadastra uma promoção.</summary>
    /// <remarks>Se um produto estiver em mais de uma promoção, vale o maior desconto. Elas não se somam.</remarks>
    /// <response code="201">Promoção cadastrada.</response>
    /// <response code="400">Dados ausentes ou inválidos.</response>
    /// <response code="422">Desconto que zera o preço, término no passado ou produto inexistente.</response>
    [HttpPost]
    [ProducesResponseType<PromocaoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PromocaoResponse>> Criar(
        SalvarPromocaoRequest request, CancellationToken cancellationToken)
    {
        var promocao = await promocaoService.CriarAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obter), new { id = promocao.Id }, promocao);
    }

    /// <summary>Edita uma promoção. Pedidos já feitos mantêm o preço cobrado.</summary>
    /// <response code="200">Promoção alterada.</response>
    /// <response code="400">Dados ausentes ou inválidos.</response>
    /// <response code="404">Promoção não encontrada.</response>
    /// <response code="422">Desconto que zera o preço ou produto inexistente.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType<PromocaoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PromocaoResponse>> Editar(
        int id, SalvarPromocaoRequest request, CancellationToken cancellationToken) =>
        ResponderOu404(await promocaoService.EditarAsync(id, request, cancellationToken));

    /// <summary>Ativa ou desativa uma promoção.</summary>
    /// <response code="200">Situação alterada.</response>
    /// <response code="400">Dados ausentes ou inválidos.</response>
    /// <response code="404">Promoção não encontrada.</response>
    /// <response code="422">A promoção já terminou, ou o desconto não serve mais para os preços atuais.</response>
    [HttpPatch("{id:int}/ativa")]
    [ProducesResponseType<PromocaoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PromocaoResponse>> DefinirAtiva(
        int id, AtivarPromocaoRequest request, CancellationToken cancellationToken) =>
        ResponderOu404(await promocaoService.DefinirAtivaAsync(id, request.Ativa!.Value, cancellationToken));

    private ActionResult<PromocaoResponse> ResponderOu404(PromocaoResponse? promocao) =>
        promocao is null ? NotFound() : Ok(promocao);
}
