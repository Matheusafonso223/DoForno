namespace DoForno.Api.Models;

/// <summary>Grupo do cardápio. Exemplo: Pizzas tradicionais.</summary>
public class Categoria
{
    public int Id { get; set; }
    public required string Nome { get; set; }

    /// <summary>Posição no cardápio, da menor para a maior.</summary>
    public int Ordem { get; set; }
    public bool Ativa { get; set; } = true;

    public List<Produto> Produtos { get; } = [];
}
