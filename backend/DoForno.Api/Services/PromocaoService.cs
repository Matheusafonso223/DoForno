using DoForno.Api.Data;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Services;

/// <summary>Consulta de promoções e cálculo do preço com desconto.</summary>
public class PromocaoService(AppDbContext db, TimeProvider relogio)
{
    /// <summary>Promoções ligadas e dentro do período, com os produtos participantes.</summary>
    public async Task<IReadOnlyList<Promocao>> ListarAtivasAsync(CancellationToken cancellationToken)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;
        return await db.Promocoes.AsNoTracking()
            .Include(p => p.Produtos)
            .Where(p => p.Ativa && p.InicioUtc <= agora && p.FimUtc > agora)
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Preço com desconto, ou nulo se o desconto zerar o preço (cadastro errado).</summary>
    public static decimal? Aplicar(Promocao promocao, decimal preco)
    {
        var valor = promocao.TipoDesconto == TipoDesconto.Percentual
            ? preco * (1 - promocao.Desconto / 100)
            : preco - promocao.Desconto;
        valor = Math.Round(valor, 2, MidpointRounding.AwayFromZero);
        return valor > 0 ? valor : null;
    }
}
