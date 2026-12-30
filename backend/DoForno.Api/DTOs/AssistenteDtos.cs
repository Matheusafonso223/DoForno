using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DoForno.Api.DTOs;

/// <summary>Mensagem do cliente para o Xau.</summary>
public record MensagemRequest
{
    public const int TamanhoMaximo = 300;

    /// <summary>Texto digitado ou do botão escolhido.</summary>
    [Required(ErrorMessage = "Escreva uma mensagem.")]
    [StringLength(TamanhoMaximo, ErrorMessage = "A mensagem deve ter até 300 caracteres.")]
    public string Mensagem { get; init; } = "";

    /// <summary>O contexto da última resposta. Vazio na primeira mensagem.</summary>
    public ContextoConversa? Contexto { get; init; }
}

/// <summary>
/// O que o Xau já sabe sobre o cliente. Vai e volta em cada mensagem: o servidor não guarda conversas.
/// </summary>
public record ContextoConversa
{
    /// <summary>Valor máximo por pizza, em reais.</summary>
    [Range(0.01, 100000, ErrorMessage = "Orçamento inválido.")]
    public decimal? Orcamento { get; init; }

    /// <summary>O que o cliente quer. Exemplo: frango.</summary>
    [MaxLength(20, ErrorMessage = "Preferências demais.")]
    public IReadOnlyList<string> Desejados { get; init; } = [];

    /// <summary>O que o cliente não quer. Exemplos: cebola, carne, lactose.</summary>
    [MaxLength(20, ErrorMessage = "Restrições demais.")]
    public IReadOnlyList<string> Evitados { get; init; } = [];

    /// <summary>O cliente falou em alergia ou intolerância.</summary>
    public bool Alergia { get; init; }

    /// <summary>Produtos já mostrados, do mais antigo para o mais recente.</summary>
    [MaxLength(50, ErrorMessage = "Histórico grande demais.")]
    public IReadOnlyList<int> Mostrados { get; init; } = [];

    /// <summary>A pergunta que o Xau acabou de fazer, se houver.</summary>
    [EnumDataType(typeof(Pergunta), ErrorMessage = "Pergunta inválida.")]
    public Pergunta Aguardando { get; init; }

    /// <summary>Mensagens seguidas que o Xau não entendeu.</summary>
    [Range(0, 1000, ErrorMessage = "Contagem inválida.")]
    public int NaoEntendidas { get; init; }
}

/// <summary>Pergunta em aberto na conversa.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Pergunta>))]
public enum Pergunta { Nenhuma, Preferencia, Orcamento }

/// <summary>Resposta do Xau.</summary>
/// <param name="Texto">Texto simples, com quebras de linha.</param>
/// <param name="Pizzas">Pizzas para mostrar em cartões. Pode estar vazio.</param>
/// <param name="Sugestoes">Botões rápidos. O texto do botão é a próxima mensagem.</param>
/// <param name="Contexto">Deve ser devolvido na próxima mensagem.</param>
/// <param name="Reiniciada">Verdadeiro quando a conversa recomeçou do zero.</param>
public record RespostaAssistente(
    string Texto,
    IReadOnlyList<PizzaSugerida> Pizzas,
    IReadOnlyList<string> Sugestoes,
    ContextoConversa Contexto,
    bool Reiniciada);

/// <summary>Pizza mostrada pelo Xau, no tamanho de menor preço.</summary>
/// <param name="Preco">Preço atual, já com a promoção, se houver.</param>
/// <param name="PrecoOriginal">Preço sem desconto. Só aparece quando há promoção.</param>
/// <param name="Promocao">Nome da promoção ativa.</param>
/// <param name="TemOutrosTamanhos">Há outros tamanhos, com preços maiores ou iguais.</param>
public record PizzaSugerida(
    int Id,
    string Nome,
    string? Descricao,
    decimal Preco,
    decimal? PrecoOriginal,
    string? Promocao,
    string Tamanho,
    int Fatias,
    bool TemOutrosTamanhos);
