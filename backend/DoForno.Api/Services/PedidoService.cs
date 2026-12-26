using System.Security.Cryptography;
using System.Text.Json;
using DoForno.Api.Data;
using DoForno.Api.DTOs;
using DoForno.Api.Errors;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace DoForno.Api.Services;

/// <summary>Criação, consulta e mudança de status dos pedidos.</summary>
public class PedidoService(AppDbContext db, TimeProvider relogio)
{
    /// <summary>
    /// Cria o pedido ou, se a chave já foi usada com o mesmo conteúdo, devolve o existente.
    /// </summary>
    public async Task<(PedidoResponse Pedido, bool Criado)> CriarAsync(
        CriarPedidoRequest request, Guid chave, CancellationToken cancellationToken)
    {
        var hash = CalcularHash(request);

        var existente = await BuscarPorChaveAsync(chave, hash, cancellationToken);
        if (existente is not null) return (existente, false);

        var itens = await MontarItensAsync(request.Itens, cancellationToken);
        var pedido = Pedido.Criar(
            request.Identificacao, request.Observacao, itens, chave, hash, AgoraUtc());
        db.Pedidos.Add(pedido);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Dois envios iguais ao mesmo tempo: o índice único recusou este. Devolve o que venceu.
            db.ChangeTracker.Clear();
            existente = await BuscarPorChaveAsync(chave, hash, cancellationToken);
            if (existente is null) throw; // O erro era outro.
            return (existente, false);
        }

        return (PedidoResponse.De(pedido), true);
    }

    public async Task<PaginaPedidosResponse> ListarAsync(
        ListarPedidosRequest request, CancellationToken cancellationToken)
    {
        var consulta = db.Pedidos.AsNoTracking();
        if (request.Status is not null)
        {
            consulta = consulta.Where(p => p.Status == request.Status);
        }

        var total = await consulta.CountAsync(cancellationToken);
        var pedidos = await consulta
            .OrderByDescending(p => p.Id)
            .Skip((request.Pagina - 1) * request.TamanhoPagina)
            .Take(request.TamanhoPagina)
            .Include(p => p.Itens)
            .Include(p => p.Historico)
            .AsSplitQuery() // Uma consulta por tabela, sem multiplicar itens por histórico.
            .ToListAsync(cancellationToken);

        return new PaginaPedidosResponse(
            [.. pedidos.Select(PedidoResponse.De)], request.Pagina, request.TamanhoPagina, total);
    }

    /// <summary>Devolve null quando o pedido não existe.</summary>
    public async Task<PedidoResponse?> ObterAsync(int id, CancellationToken cancellationToken)
    {
        var pedido = await ComDetalhes().AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return pedido is null ? null : PedidoResponse.De(pedido);
    }

    /// <summary>Devolve null quando o pedido não existe.</summary>
    public async Task<PedidoResponse?> AlterarStatusAsync(
        int id, StatusPedido statusAtual, StatusPedido novoStatus, CancellationToken cancellationToken)
    {
        var pedido = await ComDetalhes().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pedido is null) return null;

        if (pedido.Status != statusAtual)
            throw new ConflitoException(
                $"O pedido já está em {pedido.Status}. Atualize a tela antes de tentar de novo.");

        pedido.AlterarStatus(novoStatus, AgoraUtc());

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception e) when (e is DbUpdateConcurrencyException || FoiDeadlock(e))
        {
            throw new ConflitoException(
                "O pedido foi alterado por outra pessoa. Atualize a tela antes de tentar de novo.");
        }

        return PedidoResponse.De(pedido);
    }

    /// <summary>
    /// Em mudanças simultâneas no mesmo pedido, o MySQL pode detectar um deadlock (erro 1213):
    /// aceita uma delas e desfaz as outras. Para quem perdeu, é um conflito, não uma falha do banco.
    /// </summary>
    private static bool FoiDeadlock(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            if (exception is MySqlException { Number: 1213 }) return true;
        }

        return false;
    }

    private IQueryable<Pedido> ComDetalhes() =>
        db.Pedidos.Include(p => p.Itens).Include(p => p.Historico).AsSplitQuery();

    private async Task<PedidoResponse?> BuscarPorChaveAsync(
        Guid chave, string hash, CancellationToken cancellationToken)
    {
        var pedido = await ComDetalhes().AsNoTracking()
            .SingleOrDefaultAsync(p => p.ChaveIdempotencia == chave, cancellationToken);

        if (pedido is null) return null;
        if (pedido.HashConteudo != hash)
            throw new RegraDeNegocioException(
                "Esta Idempotency-Key já foi usada em um pedido diferente. Gere uma nova chave.");
        return PedidoResponse.De(pedido);
    }

    private async Task<List<ItemPedido>> MontarItensAsync(
        List<ItemPedidoRequest> itens, CancellationToken cancellationToken)
    {
        var produtoIds = itens.Select(i => i.ProdutoId).Distinct().ToList();

        // Mesmas condições do cardápio: só entra no pedido o que está à venda.
        var precos = await db.ProdutoPrecos.AsNoTracking()
            .Where(p => produtoIds.Contains(p.ProdutoId)
                && p.Produto!.Ativo && p.Produto.Categoria!.Ativa && p.Tamanho!.Ativo)
            .Select(p => new { p.ProdutoId, p.TamanhoId, p.Valor, Produto = p.Produto!.Nome, Tamanho = p.Tamanho!.Nome })
            .ToDictionaryAsync(p => (p.ProdutoId, p.TamanhoId), cancellationToken);

        return itens.Select(item =>
        {
            if (!precos.TryGetValue((item.ProdutoId, item.TamanhoId), out var preco))
                throw new RegraDeNegocioException(
                    $"O produto {item.ProdutoId} não está disponível no tamanho {item.TamanhoId}.");

            return new ItemPedido
            {
                ProdutoId = item.ProdutoId,
                TamanhoId = item.TamanhoId,
                NomeProduto = preco.Produto,
                NomeTamanho = preco.Tamanho,
                Quantidade = item.Quantidade,
                PrecoUnitario = preco.Valor
            };
        }).ToList();
    }

    private static string CalcularHash(CriarPedidoRequest request) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));

    private DateTime AgoraUtc() => relogio.GetUtcNow().UtcDateTime;
}
