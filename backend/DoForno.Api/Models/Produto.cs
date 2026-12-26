namespace DoForno.Api.Models;

/// <summary>Item do cardápio. O preço fica em <see cref="ProdutoPreco"/>, um por tamanho.</summary>
public class Produto
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public string? Descricao { get; set; }

    /// <summary>Produtos fora do cardápio são desativados, não excluídos.</summary>
    public bool Ativo { get; set; } = true;

    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public List<ProdutoPreco> Precos { get; } = [];
    public List<Ingrediente> Ingredientes { get; } = [];
    public List<Promocao> Promocoes { get; } = [];
}
