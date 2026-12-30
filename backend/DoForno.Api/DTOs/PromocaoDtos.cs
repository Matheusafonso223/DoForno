using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using DoForno.Api.Models;
using DoForno.Api.Services;

namespace DoForno.Api.DTOs;

/// <summary>Dados para cadastrar ou editar uma promoção.</summary>
public class SalvarPromocaoRequest : IValidatableObject
{
    /// <summary>Aparece para o cliente. Exemplo: Terça da Marguerita.</summary>
    [Required(ErrorMessage = "Informe o nome da promoção.")]
    [StringLength(80, ErrorMessage = "O nome deve ter até 80 caracteres.")]
    public string Nome { get; init; } = "";

    /// <summary>Anotação da equipe. Não aparece para o cliente.</summary>
    [StringLength(300, ErrorMessage = "A descrição deve ter até 300 caracteres.")]
    public string? Descricao { get; init; }

    [Required(ErrorMessage = "Informe o tipo de desconto.")]
    [EnumDataType(typeof(TipoDesconto), ErrorMessage = "Tipo de desconto inválido.")]
    public TipoDesconto? TipoDesconto { get; init; }

    /// <summary>Porcentagem (10 significa 10%) ou valor em reais, conforme o tipo.</summary>
    [Required(ErrorMessage = "Informe o desconto.")]
    [Range(0.01, 99999.99, ErrorMessage = "O desconto deve ser maior que zero.")]
    public decimal? Desconto { get; init; }

    /// <summary>Horário de Brasília, sem fuso. Exemplo: 2026-12-30T18:00.</summary>
    [Required(ErrorMessage = "Informe o início.")]
    public DateTime? Inicio { get; init; }

    /// <summary>Horário de Brasília, sem fuso. O preço normal volta neste momento.</summary>
    [Required(ErrorMessage = "Informe o término.")]
    public DateTime? Fim { get; init; }

    [Required(ErrorMessage = "Informe se a promoção está ativa.")]
    public bool? Ativa { get; init; }

    [Required(ErrorMessage = "Escolha pelo menos um produto.")]
    [MinLength(1, ErrorMessage = "Escolha pelo menos um produto.")]
    [MaxLength(200, ErrorMessage = "Produtos demais em uma promoção.")]
    public List<int> ProdutoIds { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TipoDesconto == Models.TipoDesconto.Percentual && Desconto >= 100)
            yield return new ValidationResult("O desconto percentual deve ser menor que 100%.", [nameof(Desconto)]);
        if (Desconto is { } desconto && decimal.Round(desconto, 2) != desconto)
            yield return new ValidationResult("O desconto aceita até duas casas decimais.", [nameof(Desconto)]);
        if (ProdutoIds.Distinct().Count() != ProdutoIds.Count)
            yield return new ValidationResult("Há produtos repetidos.", [nameof(ProdutoIds)]);

        foreach (var (data, campo) in new[] { (Inicio, nameof(Inicio)), (Fim, nameof(Fim)) })
        {
            if (data is { Kind: not DateTimeKind.Unspecified })
                yield return new ValidationResult("Envie as datas no horário de Brasília, sem fuso.", [campo]);
            else if (data is { Year: < 2020 or > 2100 })
                yield return new ValidationResult("Data inválida.", [campo]);
        }
        if (Fim <= Inicio)
            yield return new ValidationResult("O término deve ser depois do início.", [nameof(Fim)]);
    }
}

/// <summary>Liga ou desliga uma promoção.</summary>
public class AtivarPromocaoRequest
{
    [Required(ErrorMessage = "Informe se a promoção está ativa.")]
    public bool? Ativa { get; init; }
}

/// <summary>Situação da promoção neste momento.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SituacaoPromocao>))]
public enum SituacaoPromocao { Desativada, Agendada, Vigente, Encerrada }

/// <summary>Promoção para o painel. As datas estão no horário de Brasília.</summary>
public record PromocaoResponse(
    int Id,
    string Nome,
    string? Descricao,
    TipoDesconto TipoDesconto,
    decimal Desconto,
    DateTime Inicio,
    DateTime Fim,
    bool Ativa,
    SituacaoPromocao Situacao,
    IReadOnlyList<ProdutoEmPromocaoResponse> Produtos)
{
    public static PromocaoResponse De(Promocao promocao, DateTime agoraUtc) => new(
        promocao.Id,
        promocao.Nome,
        promocao.Descricao,
        promocao.TipoDesconto,
        promocao.Desconto,
        HorarioDeBrasilia.DeUtc(promocao.InicioUtc),
        HorarioDeBrasilia.DeUtc(promocao.FimUtc),
        promocao.Ativa,
        // O fim vem primeiro: uma promoção que terminou não volta só por ser ligada.
        promocao.FimUtc <= agoraUtc ? SituacaoPromocao.Encerrada
            : !promocao.Ativa ? SituacaoPromocao.Desativada
            : promocao.InicioUtc > agoraUtc ? SituacaoPromocao.Agendada
            : SituacaoPromocao.Vigente,
        [.. promocao.Produtos.OrderBy(p => p.Nome).Select(p => new ProdutoEmPromocaoResponse(p.Id, p.Nome,
            [.. p.Precos.OrderBy(x => x.Tamanho!.Ordem).Select(x => new PrecoEmPromocaoResponse(
                x.Tamanho!.Nome, x.Valor,
                CalculadoraDePrecos.Aplicar(promocao.TipoDesconto, promocao.Desconto, x.Valor) ?? x.Valor))]))]);
}

/// <summary>Produto participante, com os preços que esta promoção gera.</summary>
public record ProdutoEmPromocaoResponse(int Id, string Nome, IReadOnlyList<PrecoEmPromocaoResponse> Precos);

/// <summary>Preço normal e preço com o desconto, em reais.</summary>
public record PrecoEmPromocaoResponse(string Tamanho, decimal ValorOriginal, decimal Valor);
