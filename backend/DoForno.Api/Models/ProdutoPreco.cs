namespace DoForno.Api.Models;

/// <summary>Preço atual de um produto em um tamanho.</summary>
public class ProdutoPreco
{
    public int ProdutoId { get; set; }
    public Produto? Produto { get; set; }

    public int TamanhoId { get; set; }
    public Tamanho? Tamanho { get; set; }

    // decimal guarda valores em dinheiro sem os erros de arredondamento do double.
    public decimal Valor { get; set; }
}
