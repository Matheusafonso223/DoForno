namespace DoForno.Api.Models;

/// <summary>
/// Ingrediente de um produto. As características permitem que o assistente
/// recomende pizzas conforme a preferência do cliente.
/// </summary>
public class Ingrediente
{
    public int Id { get; set; }
    public required string Nome { get; set; }

    /// <summary>Inclui carnes, aves, peixes e embutidos.</summary>
    public bool ContemCarne { get; set; }
    public bool ContemLactose { get; set; }
    public bool Picante { get; set; }

    public List<Produto> Produtos { get; } = [];
}
