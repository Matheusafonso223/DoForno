namespace DoForno.Api.DTOs;

/// <summary>Números do painel. "Hoje" segue o horário de Brasília e a data da entrega.</summary>
/// <param name="NaFila">Pedidos na fila agora.</param>
/// <param name="EmPreparo">Pedidos em preparo agora.</param>
/// <param name="Prontos">Pedidos prontos, aguardando entrega.</param>
/// <param name="Entregues">Todos os pedidos entregues.</param>
/// <param name="Faturamento">Soma de todos os pedidos entregues, em reais.</param>
/// <param name="EntreguesHoje">Pedidos entregues hoje.</param>
/// <param name="FaturamentoHoje">Soma dos pedidos entregues hoje, em reais.</param>
public record IndicadoresResponse(
    int NaFila, int EmPreparo, int Prontos, int Entregues, decimal Faturamento,
    int EntreguesHoje, decimal FaturamentoHoje);
