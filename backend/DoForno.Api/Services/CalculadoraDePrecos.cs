using DoForno.Api.Models;

namespace DoForno.Api.Services;

/// <summary>Preço que o cliente paga. Original e Promocao só existem quando há desconto.</summary>
public record PrecoCalculado(decimal Valor, decimal? Original, string? Promocao);

/// <summary>
/// Único lugar que calcula descontos. O cardápio, o Xau e os pedidos usam o resultado
/// daqui, por isso mostram e cobram sempre o mesmo preço.
/// </summary>
public static class CalculadoraDePrecos
{
    /// <summary>Aplica a promoção que mais reduz o preço. Promoções não se somam.</summary>
    public static PrecoCalculado Calcular(int produtoId, decimal preco, IEnumerable<Promocao> ativas)
    {
        var melhor = ativas
            .Where(p => p.Produtos.Any(x => x.Id == produtoId))
            .Select(p => (p.Nome, Valor: Aplicar(p.TipoDesconto, p.Desconto, preco)))
            .Where(p => p.Valor is not null)
            .OrderBy(p => p.Valor)
            .FirstOrDefault();

        return melhor.Valor is { } valor
            ? new PrecoCalculado(valor, preco, melhor.Nome)
            : new PrecoCalculado(preco, null, null);
    }

    /// <summary>
    /// Preço com o desconto, arredondado para centavos. Nulo quando o desconto não serve para
    /// este preço: zera, deixa negativo ou não muda nada. Nesse caso vale o preço normal.
    /// </summary>
    public static decimal? Aplicar(TipoDesconto tipo, decimal desconto, decimal preco)
    {
        var valor = tipo == TipoDesconto.Percentual ? preco * (1 - desconto / 100) : preco - desconto;
        valor = Math.Round(valor, 2, MidpointRounding.AwayFromZero);
        return valor > 0 && valor < preco ? valor : null;
    }
}
