using DoForno.Api.DTOs;

namespace DoForno.Api.Services.Assistente;

/// <summary>Como terminou a busca.</summary>
public enum Situacao
{
    /// <summary>As pizzas atendem a tudo o que foi pedido.</summary>
    Atende,
    /// <summary>Cada pizza atende a uma parte do desejo, como em "calabresa e marguerita".</summary>
    Parcial,
    /// <summary>Atendem às restrições e ao orçamento, mas não ao desejo.</summary>
    SemODesejo,
    /// <summary>Atendem às restrições, mas passam do orçamento.</summary>
    AcimaDoOrcamento,
    /// <summary>Nenhuma pizza atende às restrições.</summary>
    RestricoesSemOpcao,
    /// <summary>O cadastro não permite confirmar a restrição.</summary>
    NaoConfirmavel,
    /// <summary>Nenhuma pizza à venda.</summary>
    CardapioVazio
}

/// <param name="Desejada">A pizza que o cliente queria e não pôde ser oferecida, se houver.</param>
public record Selecao(Situacao Situacao, IReadOnlyList<Pizza> Pizzas, Pizza? Desejada = null);

/// <summary>
/// Escolhe pizzas do cardápio. Restrições nunca são ignoradas; o desejo e o orçamento podem
/// ser, desde que a situação devolvida diga isso.
/// </summary>
public class Recomendador(Random sorteio)
{
    public const int Limite = 3;

    /// <summary>As melhores opções: primeiro promoções, depois menor preço.</summary>
    public Selecao Recomendar(IReadOnlyList<Pizza> cardapio, ContextoConversa contexto, IEnumerable<int>? evitarIds = null)
    {
        var selecao = Filtrar(cardapio, contexto);
        var pizzas = Preterir(selecao.Pizzas, evitarIds)
            .OrderBy(p => p.Oferta!.Promocao is null)
            .ThenBy(p => p.Oferta!.Preco)
            .ThenBy(p => p.Nome);
        return selecao with { Pizzas = [.. pizzas.Take(Limite)] };
    }

    /// <summary>Da mais barata para a mais cara.</summary>
    public Selecao Economizar(IReadOnlyList<Pizza> cardapio, ContextoConversa contexto)
    {
        var selecao = Filtrar(cardapio, contexto);
        return selecao with { Pizzas = [.. selecao.Pizzas.OrderBy(p => p.Oferta!.Preco).ThenBy(p => p.Nome).Take(Limite)] };
    }

    /// <summary>A mais barata; mais de uma se houver empate.</summary>
    public Selecao MaisBarata(IReadOnlyList<Pizza> cardapio, ContextoConversa contexto)
    {
        var selecao = Filtrar(cardapio, contexto);
        if (selecao.Pizzas.Count == 0) return selecao;
        var menor = selecao.Pizzas.Min(p => p.Oferta!.Preco);
        return selecao with { Pizzas = [.. selecao.Pizzas.Where(p => p.Oferta!.Preco == menor)] };
    }

    /// <summary>Uma pizza ao acaso entre as permitidas, evitando repetir as já mostradas.</summary>
    public Selecao Surpreender(IReadOnlyList<Pizza> cardapio, ContextoConversa contexto)
    {
        var selecao = Filtrar(cardapio, contexto);
        if (selecao.Pizzas.Count == 0) return selecao;
        var opcoes = Preterir(selecao.Pizzas, contexto.Mostrados);
        return selecao with { Pizzas = [opcoes[sorteio.Next(opcoes.Count)]] };
    }

    /// <summary>As pizzas com promoção ativa que respeitam as restrições.</summary>
    public Selecao EmPromocao(IReadOnlyList<Pizza> cardapio, ContextoConversa contexto) =>
        Filtrar([.. cardapio.Where(p => p.Oferta?.Promocao is not null)], contexto);

    private static Selecao Filtrar(IReadOnlyList<Pizza> cardapio, ContextoConversa contexto)
    {
        var aVenda = cardapio.Where(p => p.Oferta is not null).ToList();
        if (aVenda.Count == 0) return new Selecao(Situacao.CardapioVazio, []);

        // Um alérgeno que o cadastro não informa: não há como recomendar com segurança.
        if (contexto.Evitados.Any(t => !Alimentos.PodeConfirmarAusencia(t) && !aVenda.Any(p => p.Leva(t))))
            return new Selecao(Situacao.NaoConfirmavel, []);

        var permitidas = aVenda.Where(p => p.RespeitaRestricoes(contexto.Evitados)).ToList();
        if (permitidas.Count == 0)
        {
            var faltaCadastro = aVenda.Any(p => p.Ingredientes.Count == 0);
            return new Selecao(faltaCadastro ? Situacao.NaoConfirmavel : Situacao.RestricoesSemOpcao, []);
        }

        var desejada = contexto.Desejados.Count == 0 ? null
            : cardapio.FirstOrDefault(p => contexto.Desejados.All(p.NomeTem))
                ?? cardapio.FirstOrDefault(p => contexto.Desejados.All(p.Leva));

        var cabem = permitidas.Where(p => contexto.Orcamento is null || p.Oferta!.Preco <= contexto.Orcamento).ToList();
        if (cabem.Count == 0)
        {
            var menor = permitidas.Min(p => p.Oferta!.Preco);
            return new Selecao(Situacao.AcimaDoOrcamento, [.. permitidas.Where(p => p.Oferta!.Preco == menor)], desejada);
        }

        if (contexto.Desejados.Count == 0) return new Selecao(Situacao.Atende, cabem);

        // "De queijo" prefere a Quatro queijos a toda pizza que leva mussarela.
        var pedidas = cabem.Where(p => contexto.Desejados.All(p.NomeTem)).ToList();
        if (pedidas.Count == 0) pedidas = [.. cabem.Where(p => contexto.Desejados.All(p.Leva))];
        if (pedidas.Count > 0) return new Selecao(Situacao.Atende, pedidas);

        var partes = desejada is not null ? []
            : cabem.Where(p => contexto.Desejados.Any(p.NomeTem)).ToList();
        return partes.Count > 0
            ? new Selecao(Situacao.Parcial, partes)
            : new Selecao(Situacao.SemODesejo, cabem, desejada);
    }

    private static IReadOnlyList<Pizza> Preterir(IReadOnlyList<Pizza> pizzas, IEnumerable<int>? ids)
    {
        if (ids is null) return pizzas;
        var novas = pizzas.Where(p => !ids.Contains(p.Id)).ToList();
        return novas.Count > 0 ? novas : pizzas;
    }
}
