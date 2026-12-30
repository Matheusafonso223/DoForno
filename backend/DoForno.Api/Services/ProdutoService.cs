using DoForno.Api.Data;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Services;

/// <summary>
/// Regras de consulta do cardápio. É a fonte dos preços para a página, o Xau e os pedidos.
/// </summary>
public class ProdutoService(AppDbContext db, PromocaoService promocoes)
{
    /// <summary>
    /// Lista o que pode ser vendido: produto e categoria ativos,
    /// com preço em pelo menos um tamanho ativo. Com incluirIndisponiveis, traz também os
    /// produtos ativos sem preço à venda, para o cliente saber que existem.
    /// </summary>
    public async Task<IReadOnlyList<ProdutoResponse>> ListarAsync(
        int? categoriaId, bool incluirIndisponiveis, CancellationToken cancellationToken)
    {
        var consulta = db.Produtos.Where(p => p.Ativo && p.Categoria!.Ativa);

        if (!incluirIndisponiveis)
        {
            consulta = consulta.Where(p => p.Precos.Any(preco => preco.Tamanho!.Ativo));
        }

        if (categoriaId is not null)
        {
            consulta = consulta.Where(p => p.CategoriaId == categoriaId);
        }

        // O Select busca no banco somente as colunas usadas na resposta.
        var produtos = await consulta
            .OrderBy(p => p.Categoria!.Ordem)
            .ThenBy(p => p.Nome)
            .Select(p => new ProdutoResponse(
                p.Id,
                p.Nome,
                p.Descricao,
                new CategoriaResponse(p.Categoria!.Id, p.Categoria.Nome),
                p.Precos
                    .Where(preco => preco.Tamanho!.Ativo)
                    .OrderBy(preco => preco.Tamanho!.Ordem)
                    .Select(preco => new PrecoResponse(
                        preco.TamanhoId, preco.Tamanho!.Nome, preco.Tamanho.Fatias, preco.Valor, null, null))
                    .ToList(),
                p.Ingredientes.OrderBy(i => i.Nome).Select(i => i.Nome).ToList()))
            .AsSplitQuery() // Preços e ingredientes em consultas separadas, sem multiplicar linhas.
            .ToListAsync(cancellationToken);

        var ativas = await promocoes.ListarAtivasAsync(cancellationToken);
        return [.. produtos.Select(p => p with { Precos = [.. p.Precos.Select(preco => ComPromocao(p.Id, preco, ativas))] })];
    }

    private static PrecoResponse ComPromocao(int produtoId, PrecoResponse preco, IReadOnlyList<Promocao> ativas)
    {
        var calculado = CalculadoraDePrecos.Calcular(produtoId, preco.Valor, ativas);
        return preco with { Valor = calculado.Valor, ValorOriginal = calculado.Original, Promocao = calculado.Promocao };
    }
}
