namespace DoForno.Api.Models;

/// <summary>
/// Item de um pedido. Nome e preço são cópias feitas na criação: mudar o cardápio
/// depois não altera pedidos antigos.
/// </summary>
public class ItemPedido
{
    public int Id { get; set; }
    public int PedidoId { get; set; }

    public int ProdutoId { get; set; }
    public int TamanhoId { get; set; }

    public required string NomeProduto { get; set; }
    public required string NomeTamanho { get; set; }
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }

    public decimal Subtotal => PrecoUnitario * Quantidade;
}
