using DoForno.Api.Data;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Services;

/// <summary>Reúne em uma resposta tudo o que o painel da cozinha mostra.</summary>
public class PainelService(AppDbContext db, TimeProvider relogio)
{
    public async Task<PainelResponse> ObterAsync(CancellationToken cancellationToken)
    {
        var (inicioUtc, fimUtc) = HorarioDeBrasilia.Hoje(relogio);

        // Pedidos em andamento, de qualquer dia, e os entregues hoje.
        var pedidos = await db.Pedidos.AsNoTracking()
            .Where(p => p.Status == StatusPedido.NaFila
                || p.Status == StatusPedido.EmPreparo
                || p.Status == StatusPedido.Pronto
                || (p.Status == StatusPedido.Entregue
                    && p.EntregueEmUtc >= inicioUtc && p.EntregueEmUtc < fimUtc))
            .OrderBy(p => p.Id)
            .Include(p => p.Itens)
            .Include(p => p.Historico)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        // Os números saem da mesma lista, por isso sempre combinam com os cartões.
        int Contar(StatusPedido status) => pedidos.Count(p => p.Status == status);

        return new PainelResponse(
            NaFila: Contar(StatusPedido.NaFila),
            EmPreparo: Contar(StatusPedido.EmPreparo),
            Prontos: Contar(StatusPedido.Pronto),
            EntreguesHoje: Contar(StatusPedido.Entregue),
            FaturamentoHoje: pedidos.Where(p => p.Status == StatusPedido.Entregue).Sum(p => p.ValorTotal),
            Pedidos: [.. pedidos.Select(PedidoResponse.De)]);
    }
}
