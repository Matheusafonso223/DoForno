namespace DoForno.Api.DTOs;

/// <summary>Produto do cardápio.</summary>
/// <param name="Precos">Um por tamanho à venda. Vazio quando o produto está indisponível.</param>
/// <param name="Ingredientes">Nomes dos ingredientes cadastrados. Pode estar vazio.</param>
public record ProdutoResponse(
    int Id,
    string Nome,
    string? Descricao,
    CategoriaResponse Categoria,
    IReadOnlyList<PrecoResponse> Precos,
    IReadOnlyList<string> Ingredientes);

/// <summary>Categoria do produto.</summary>
public record CategoriaResponse(int Id, string Nome);

/// <summary>Preço do produto em um tamanho, em reais.</summary>
/// <param name="Valor">O que o cliente paga agora, já com a promoção, se houver.</param>
/// <param name="ValorOriginal">Preço sem desconto. Só existe quando há promoção.</param>
/// <param name="Promocao">Nome da promoção aplicada.</param>
public record PrecoResponse(
    int TamanhoId, string Tamanho, int Fatias, decimal Valor, decimal? ValorOriginal, string? Promocao);
