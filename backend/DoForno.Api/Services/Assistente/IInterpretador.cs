using DoForno.Api.DTOs;

namespace DoForno.Api.Services.Assistente;

/// <summary>O que o cliente quer fazer.</summary>
public enum Intencao
{
    Desconhecida, Saudacao, Agradecimento, Despedida, Identidade, Ajuda, Reiniciar,
    VerCardapio, Recomendar, OutraOpcao, Economizar, MaisBarata, Promocoes, Surpreender,
    Ingredientes, Preco, Alergia, FazerPedido, FalarComEquipe
}

/// <summary>Uma mensagem já entendida. Os termos seguem o vocabulário de <see cref="Alimentos"/>.</summary>
public record Interpretacao(Intencao Intencao)
{
    public decimal? Orcamento { get; init; }
    public IReadOnlyList<string> Desejados { get; init; } = [];
    public IReadOnlyList<string> Evitados { get; init; } = [];
    public bool Alergia { get; init; }

    /// <summary>Produto citado, para perguntas como "o que vem na Calabresa?".</summary>
    public int? ProdutoId { get; init; }
}

/// <summary>
/// Transforma texto em intenção e preferências. É o ponto de troca para uma IA no futuro: outra
/// classe pode implementar esta interface sem mudar as recomendações nem os preços, que vêm do banco.
/// </summary>
public interface IInterpretador
{
    Task<Interpretacao> InterpretarAsync(
        string mensagem, ContextoConversa contexto, IReadOnlyList<Pizza> cardapio, CancellationToken cancellationToken);
}
