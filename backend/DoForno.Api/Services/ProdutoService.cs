using DoForno.Api.Data;
using DoForno.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Services;

/// <summary>Regras de consulta do cardápio.</summary>
public class ProdutoService(AppDbContext db)
{
    /// <summary>
    /// Lista o que pode ser vendido: produto e categoria ativos,
    /// com preço em pelo menos um tamanho ativo.
    /// </summary>
    public async Task<IReadOnlyList<ProdutoResponse>> ListarAsync(
        int? categoriaId, CancellationToken cancellationToken)
    {
        var consulta = db.Produtos.Where(p =>
            p.Ativo && p.Categoria!.Ativa && p.Precos.Any(preco => preco.Tamanho!.Ativo));

        if (categoriaId is not null)
        {
            consulta = consulta.Where(p => p.CategoriaId == categoriaId);
        }

        // O Select busca no banco somente as colunas usadas na resposta.
        return await consulta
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
                        preco.TamanhoId, preco.Tamanho!.Nome, preco.Tamanho.Fatias, preco.Valor))
                    .ToList()))
            .ToListAsync(cancellationToken);
    }
}
