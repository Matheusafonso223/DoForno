using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using DoForno.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Controllers;

[ApiController]
[Route("api/pedidos")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
public class PedidosController(PedidoService pedidoService) : ControllerBase
{
    /// <summary>Cria um pedido na fila, com os preços atuais do cardápio.</summary>
    /// <remarks>
    /// Gere um GUID novo para cada pedido e repita o mesmo valor ao reenviar.
    /// Um reenvio devolve o pedido já criado, sem duplicar.
    /// </remarks>
    /// <param name="chave">GUID que identifica esta tentativa de criação.</param>
    /// <param name="request">Identificação, observação e itens.</param>
    /// <response code="201">Pedido criado.</response>
    /// <response code="200">Reenvio: o pedido já existia e foi devolvido.</response>
    /// <response code="400">Dados ausentes ou inválidos.</response>
    /// <response code="422">Produto indisponível, ou chave já usada em outro pedido.</response>
    [HttpPost]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PedidoResponse>> Criar(
        [FromHeader(Name = "Idempotency-Key"), Required(ErrorMessage = "Envie o cabeçalho Idempotency-Key com um GUID.")]
        [Description("GUID que identifica esta tentativa de criação. Repita o mesmo valor ao reenviar.")]
        Guid? chave,
        CriarPedidoRequest request,
        CancellationToken cancellationToken)
    {
        var (pedido, criado) = await pedidoService.CriarAsync(request, chave!.Value, cancellationToken);
        return criado
            ? CreatedAtAction(nameof(Obter), new { id = pedido.Id }, pedido)
            : Ok(pedido);
    }

    /// <summary>Lista os pedidos em páginas, do mais recente para o mais antigo.</summary>
    /// <response code="200">Página encontrada. A lista pode estar vazia.</response>
    /// <response code="400">Filtro ou página inválidos.</response>
    [HttpGet]
    [ProducesResponseType<PaginaPedidosResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginaPedidosResponse>> Listar(
        [FromQuery] ListarPedidosRequest request, CancellationToken cancellationToken)
    {
        return Ok(await pedidoService.ListarAsync(request, cancellationToken));
    }

    /// <summary>Consulta um pedido, com itens e histórico de status.</summary>
    /// <response code="200">Pedido encontrado.</response>
    /// <response code="404">Pedido não encontrado.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoResponse>> Obter(int id, CancellationToken cancellationToken)
    {
        return ResponderOu404(await pedidoService.ObterAsync(id, cancellationToken));
    }

    /// <summary>Avança ou volta o pedido uma etapa.</summary>
    /// <remarks>Caminhos: NaFila ↔ EmPreparo ↔ Pronto ↔ Entregue.</remarks>
    /// <response code="200">Status alterado.</response>
    /// <response code="400">Status ausente ou inválido.</response>
    /// <response code="404">Pedido não encontrado.</response>
    /// <response code="409">Mudança não permitida, ou pedido já alterado por outra pessoa.</response>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoResponse>> AlterarStatus(
        int id, AlterarStatusRequest request, CancellationToken cancellationToken)
    {
        return ResponderOu404(await pedidoService.AlterarStatusAsync(
            id, request.StatusAtual!.Value, request.NovoStatus!.Value, cancellationToken));
    }

    /// <summary>Cancela um pedido na fila, em preparo ou pronto. Não pode ser desfeito.</summary>
    /// <response code="200">Pedido cancelado.</response>
    /// <response code="400">Status atual ausente ou inválido.</response>
    /// <response code="404">Pedido não encontrado.</response>
    /// <response code="409">Pedido já entregue, já cancelado ou alterado por outra pessoa.</response>
    [HttpPost("{id:int}/cancelamento")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoResponse>> Cancelar(
        int id, CancelarPedidoRequest request, CancellationToken cancellationToken)
    {
        return ResponderOu404(await pedidoService.AlterarStatusAsync(
            id, request.StatusAtual!.Value, StatusPedido.Cancelado, cancellationToken));
    }

    private ActionResult<PedidoResponse> ResponderOu404(PedidoResponse? pedido) =>
        pedido is null ? NotFound() : Ok(pedido);
}
