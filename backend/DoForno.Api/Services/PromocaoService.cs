using DoForno.Api.Data;
using DoForno.Api.DTOs;
using DoForno.Api.Errors;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Services;

/// <summary>Cadastro e consulta de promoções. O cálculo fica em <see cref="CalculadoraDePrecos"/>.</summary>
public class PromocaoService(AppDbContext db, TimeProvider relogio)
{
    /// <summary>Promoções ligadas e dentro do período, com os produtos participantes.</summary>
    public async Task<IReadOnlyList<Promocao>> ListarAtivasAsync(CancellationToken cancellationToken)
    {
        var agora = AgoraUtc();
        return await db.Promocoes.AsNoTracking()
            .Include(p => p.Produtos)
            .Where(p => p.Ativa && p.InicioUtc <= agora && p.FimUtc > agora)
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Todas as promoções, da que começa por último para a mais antiga.</summary>
    public async Task<IReadOnlyList<PromocaoResponse>> ListarAsync(CancellationToken cancellationToken)
    {
        var promocoes = await ComPrecos().AsNoTracking()
            .OrderByDescending(p => p.InicioUtc).ThenByDescending(p => p.Id)
            .ToListAsync(cancellationToken);
        return [.. promocoes.Select(p => PromocaoResponse.De(p, AgoraUtc()))];
    }

    /// <summary>Devolve null quando a promoção não existe.</summary>
    public async Task<PromocaoResponse?> ObterAsync(int id, CancellationToken cancellationToken)
    {
        var promocao = await ComPrecos().AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return promocao is null ? null : PromocaoResponse.De(promocao, AgoraUtc());
    }

    public async Task<PromocaoResponse> CriarAsync(SalvarPromocaoRequest request, CancellationToken cancellationToken)
    {
        var promocao = new Promocao { Nome = "" };
        await PreencherAsync(promocao, request, cancellationToken);
        RecusarEncerrada(promocao);

        db.Promocoes.Add(promocao);
        await db.SaveChangesAsync(cancellationToken);
        return PromocaoResponse.De(promocao, AgoraUtc());
    }

    /// <summary>Devolve null quando a promoção não existe. Pedidos já feitos não mudam.</summary>
    public async Task<PromocaoResponse?> EditarAsync(
        int id, SalvarPromocaoRequest request, CancellationToken cancellationToken)
    {
        var promocao = await ComPrecos().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (promocao is null) return null;

        await PreencherAsync(promocao, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return PromocaoResponse.De(promocao, AgoraUtc());
    }

    /// <summary>Liga ou desliga sem alterar o resto. Devolve null quando a promoção não existe.</summary>
    public async Task<PromocaoResponse?> DefinirAtivaAsync(int id, bool ativa, CancellationToken cancellationToken)
    {
        var promocao = await ComPrecos().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (promocao is null) return null;

        if (ativa && !promocao.Ativa)
        {
            // O cardápio pode ter mudado enquanto ela estava desligada.
            RecusarEncerrada(promocao);
            ValidarDesconto(promocao);
        }

        promocao.Ativa = ativa;
        await db.SaveChangesAsync(cancellationToken);
        return PromocaoResponse.De(promocao, AgoraUtc());
    }

    private async Task PreencherAsync(
        Promocao promocao, SalvarPromocaoRequest request, CancellationToken cancellationToken)
    {
        var produtos = await db.Produtos
            .Where(p => request.ProdutoIds.Contains(p.Id))
            .Include(p => p.Precos).ThenInclude(p => p.Tamanho)
            .ToListAsync(cancellationToken);
        if (produtos.Count != request.ProdutoIds.Count)
            throw new RegraDeNegocioException("Um dos produtos escolhidos não existe mais. Atualize a página.");

        promocao.Nome = request.Nome.Trim();
        promocao.Descricao = string.IsNullOrWhiteSpace(request.Descricao) ? null : request.Descricao.Trim();
        promocao.TipoDesconto = request.TipoDesconto!.Value;
        promocao.Desconto = request.Desconto!.Value;
        promocao.InicioUtc = HorarioDeBrasilia.ParaUtc(request.Inicio!.Value);
        promocao.FimUtc = HorarioDeBrasilia.ParaUtc(request.Fim!.Value);
        promocao.Ativa = request.Ativa!.Value;
        promocao.Produtos.Clear();
        promocao.Produtos.AddRange(produtos);
        ValidarDesconto(promocao);
    }

    /// <summary>O desconto precisa funcionar em todos os tamanhos de todos os produtos escolhidos.</summary>
    private static void ValidarDesconto(Promocao promocao)
    {
        foreach (var produto in promocao.Produtos)
        {
            var invalido = produto.Precos.FirstOrDefault(p =>
                CalculadoraDePrecos.Aplicar(promocao.TipoDesconto, promocao.Desconto, p.Valor) is null);
            if (invalido is not null)
                throw new RegraDeNegocioException(
                    $"Este desconto não serve para {produto.Nome} ({invalido.Tamanho!.Nome}): "
                    + "o preço final precisa ser maior que zero e menor que o preço normal.");
        }
    }

    private void RecusarEncerrada(Promocao promocao)
    {
        if (promocao.FimUtc <= AgoraUtc())
            throw new RegraDeNegocioException("O término já passou. Escolha uma data futura.");
    }

    private IQueryable<Promocao> ComPrecos() =>
        db.Promocoes.Include(p => p.Produtos).ThenInclude(p => p.Precos).ThenInclude(p => p.Tamanho).AsSplitQuery();

    private DateTime AgoraUtc() => relogio.GetUtcNow().UtcDateTime;
}
