using DoForno.Api.Data;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Services;

/// <summary>Números do painel, calculados pelo banco.</summary>
public class IndicadorService(AppDbContext db, TimeProvider relogio)
{
    private static readonly TimeZoneInfo Brasilia =
        TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public async Task<IndicadoresResponse> ObterAsync(CancellationToken cancellationToken)
    {
        var porStatus = await db.Pedidos
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Quantidade = g.Count(), Valor = g.Sum(p => p.ValorTotal) })
            .ToDictionaryAsync(g => g.Status, cancellationToken);

        // O dia começa à meia-noite de Brasília, mas as datas do banco estão em UTC.
        var hoje = TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), Brasilia).Date;
        var inicioUtc = TimeZoneInfo.ConvertTimeToUtc(hoje, Brasilia);
        var fimUtc = TimeZoneInfo.ConvertTimeToUtc(hoje.AddDays(1), Brasilia);

        var entreguesHoje = db.Pedidos.Where(p => p.Status == StatusPedido.Entregue
            && p.EntregueEmUtc >= inicioUtc && p.EntregueEmUtc < fimUtc);

        var entregues = porStatus.GetValueOrDefault(StatusPedido.Entregue);
        return new IndicadoresResponse(
            NaFila: porStatus.GetValueOrDefault(StatusPedido.NaFila)?.Quantidade ?? 0,
            EmPreparo: porStatus.GetValueOrDefault(StatusPedido.EmPreparo)?.Quantidade ?? 0,
            Prontos: porStatus.GetValueOrDefault(StatusPedido.Pronto)?.Quantidade ?? 0,
            Entregues: entregues?.Quantidade ?? 0,
            Faturamento: entregues?.Valor ?? 0,
            EntreguesHoje: await entreguesHoje.CountAsync(cancellationToken),
            FaturamentoHoje: await entreguesHoje.SumAsync(p => p.ValorTotal, cancellationToken));
    }
}
