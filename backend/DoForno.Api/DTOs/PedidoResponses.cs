using DoForno.Api.Models;

namespace DoForno.Api.DTOs;

/// <summary>Pedido completo. As datas estão em UTC.</summary>
public record PedidoResponse(
    int Id,
    string Identificacao,
    string? Observacao,
    StatusPedido Status,
    decimal ValorTotal,
    DateTime CriadoEmUtc,
    DateTime? EntregueEmUtc,
    IReadOnlyList<ItemPedidoResponse> Itens,
    IReadOnlyList<HistoricoStatusResponse> Historico)
{
    public static PedidoResponse De(Pedido pedido) => new(
        pedido.Id,
        pedido.Identificacao,
        pedido.Observacao,
        pedido.Status,
        pedido.ValorTotal,
        pedido.CriadoEmUtc,
        pedido.EntregueEmUtc,
        [.. pedido.Itens.OrderBy(i => i.Id).Select(i => new ItemPedidoResponse(
            i.ProdutoId, i.NomeProduto, i.TamanhoId, i.NomeTamanho,
            i.Quantidade, i.PrecoUnitario, i.Subtotal))],
        [.. pedido.Historico.OrderBy(h => h.Id).Select(h => new HistoricoStatusResponse(
            h.StatusAnterior, h.StatusNovo, h.AlteradoEmUtc))]);
}

/// <summary>Item com o nome e o preço do momento da compra.</summary>
public record ItemPedidoResponse(
    int ProdutoId, string Produto, int TamanhoId, string Tamanho,
    int Quantidade, decimal PrecoUnitario, decimal Subtotal);

/// <summary>Mudança de status registrada.</summary>
public record HistoricoStatusResponse(
    StatusPedido? StatusAnterior, StatusPedido StatusNovo, DateTime AlteradoEmUtc);

/// <summary>Uma página da listagem, do pedido mais recente para o mais antigo.</summary>
public record PaginaPedidosResponse(
    IReadOnlyList<PedidoResponse> Pedidos, int Pagina, int TamanhoPagina, int Total);
