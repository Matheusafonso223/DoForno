namespace DoForno.Api.DTOs;

/// <summary>Situação do painel em um único momento. "Hoje" segue o horário de Brasília.</summary>
/// <param name="NaFila">Pedidos na fila agora.</param>
/// <param name="EmPreparo">Pedidos em preparo agora.</param>
/// <param name="Prontos">Pedidos prontos, aguardando entrega.</param>
/// <param name="EntreguesHoje">Pedidos entregues hoje.</param>
/// <param name="FaturamentoHoje">Soma dos pedidos entregues hoje, em reais.</param>
/// <param name="Pedidos">Pedidos em andamento e entregues hoje, do mais antigo para o mais recente.</param>
public record PainelResponse(
    int NaFila, int EmPreparo, int Prontos, int EntreguesHoje, decimal FaturamentoHoje,
    IReadOnlyList<PedidoResponse> Pedidos);
