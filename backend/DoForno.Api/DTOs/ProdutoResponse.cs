namespace DoForno.Api.DTOs;

/// <summary>Produto disponível no cardápio.</summary>
public record ProdutoResponse(
    int Id,
    string Nome,
    string? Descricao,
    CategoriaResponse Categoria,
    IReadOnlyList<PrecoResponse> Precos);

/// <summary>Categoria do produto.</summary>
public record CategoriaResponse(int Id, string Nome);

/// <summary>Preço do produto em um tamanho, em reais.</summary>
public record PrecoResponse(int TamanhoId, string Tamanho, int Fatias, decimal Valor);
