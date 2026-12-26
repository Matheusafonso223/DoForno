namespace DoForno.Api.Models;

/// <summary>Registro de uma mudança de status. O primeiro não tem status anterior.</summary>
public class HistoricoStatus
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public StatusPedido? StatusAnterior { get; set; }
    public StatusPedido StatusNovo { get; set; }
    public DateTime AlteradoEmUtc { get; set; }
}
