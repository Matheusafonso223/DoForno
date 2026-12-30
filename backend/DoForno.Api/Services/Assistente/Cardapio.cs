using DoForno.Api.Data;
using DoForno.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Services.Assistente;

/// <summary>Uma pizza do banco, pronta para ser comparada com o que o cliente pediu.</summary>
public class Pizza
{
    private readonly HashSet<string> _palavrasDoNome;
    private readonly HashSet<string> _palavrasDosIngredientes;
    private readonly bool _carne, _lactose, _picante;

    public Pizza(ProdutoResponse produto, IReadOnlyList<Models.Ingrediente> ingredientes, PizzaSugerida? oferta)
    {
        Id = produto.Id;
        Nome = produto.Nome;
        NomeNormalizado = string.Join(' ', Normalizador.Palavras(produto.Nome));
        Ingredientes = [.. ingredientes.Select(i => i.Nome)];
        Oferta = oferta;
        _palavrasDoNome = Alimentos.PalavrasDoNome(produto.Nome);
        _palavrasDosIngredientes = [.. ingredientes.SelectMany(i => Alimentos.PalavrasDoNome(i.Nome))];
        _carne = ingredientes.Any(i => i.ContemCarne);
        _lactose = ingredientes.Any(i => i.ContemLactose);
        _picante = ingredientes.Any(i => i.Picante);
    }

    public int Id { get; }
    public string Nome { get; }
    public string NomeNormalizado { get; }
    public IReadOnlyList<string> Ingredientes { get; }

    /// <summary>Preço atual. Nulo quando a pizza está indisponível.</summary>
    public PizzaSugerida? Oferta { get; }

    public IEnumerable<string> Palavras => _palavrasDoNome.Concat(_palavrasDosIngredientes);

    public bool NomeTem(string termo) => NomeNormalizado == termo || _palavrasDoNome.Contains(termo);

    /// <summary>O nome ou os ingredientes cadastrados correspondem ao termo?</summary>
    public bool Leva(string termo) => NomeTem(termo) || termo switch
    {
        Alimentos.Carne => _carne,
        Alimentos.Lactose => _lactose,
        Alimentos.Picante => _picante,
        Alimentos.Queijo => _palavrasDosIngredientes.Any(Alimentos.EhQueijo),
        _ => _palavrasDosIngredientes.Contains(termo)
    };

    /// <summary>Sem ingredientes cadastrados não dá para afirmar que a pizza não leva algo.</summary>
    public bool RespeitaRestricoes(IEnumerable<string> evitados) =>
        evitados.All(termo => Ingredientes.Count > 0 && !Leva(termo));
}

/// <summary>Reúne produtos, ingredientes e promoções usando os serviços que já existem.</summary>
public class LeitorDeCardapio(ProdutoService produtos, PromocaoService promocoes, AppDbContext db)
{
    public async Task<IReadOnlyList<Pizza>> LerAsync(CancellationToken cancellationToken)
    {
        var lista = await produtos.ListarAsync(null, incluirIndisponiveis: true, cancellationToken);
        var ativas = await promocoes.ListarAtivasAsync(cancellationToken);
        var ingredientes = await db.Ingredientes.AsNoTracking().ToDictionaryAsync(i => i.Nome, cancellationToken);

        return [.. lista.Select(produto => new Pizza(
            produto,
            [.. produto.Ingredientes.Where(ingredientes.ContainsKey).Select(nome => ingredientes[nome])],
            Ofertar(produto, ativas)))];
    }

    // O menor preço entre os tamanhos, com a melhor promoção. Promoções não se somam.
    private static PizzaSugerida? Ofertar(ProdutoResponse produto, IReadOnlyList<Models.Promocao> ativas)
    {
        var doProduto = ativas.Where(p => p.Produtos.Any(x => x.Id == produto.Id)).ToList();
        return produto.Precos
            .Select(preco =>
            {
                var melhor = doProduto
                    .Select(p => (p.Nome, Valor: PromocaoService.Aplicar(p, preco.Valor)))
                    .Where(p => p.Valor < preco.Valor)
                    .OrderBy(p => p.Valor)
                    .FirstOrDefault();
                return new PizzaSugerida(
                    produto.Id, produto.Nome, produto.Descricao,
                    melhor.Valor ?? preco.Valor,
                    melhor.Valor is null ? null : preco.Valor,
                    melhor.Nome,
                    preco.Tamanho, preco.Fatias, produto.Precos.Count > 1);
            })
            .MinBy(oferta => oferta.Preco);
    }
}
