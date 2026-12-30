using DoForno.Api.DTOs;

namespace DoForno.Api.Services.Assistente;

/// <summary>
/// Conduz a conversa: lê o cardápio, pede a interpretação, atualiza o contexto,
/// busca as pizzas e monta a resposta.
/// </summary>
public class AssistenteService(
    LeitorDeCardapio leitor, IInterpretador interpretador, Recomendador recomendador, Redator redator)
{
    /// <summary>Textos dos botões rápidos. Cada um é enviado como uma mensagem comum.</summary>
    public static class Botoes
    {
        public const string Cardapio = "Ver cardápio";
        public const string Recomendar = "Me recomende uma pizza";
        public const string Economizar = "Quero economizar";
        public const string Promocoes = "Ver promoções";
        public const string Surpreender = "Surpreenda-me";
        public const string Reiniciar = "Reiniciar atendimento";
        public const string Outra = "Quero outra opção";
        public const string Queijo = "Quero de queijo";
        public const string Frango = "Quero frango";
        public const string SemCarne = "Sem carne";
        public const string MaisBarata = "Qual é a mais barata?";
        public const string Ingredientes = "Quais os ingredientes?";

        public static readonly string[] Iniciais = [Cardapio, Recomendar, Economizar, Promocoes, Surpreender];
    }

    public async Task<RespostaAssistente> ResponderAsync(MensagemRequest request, CancellationToken cancellationToken)
    {
        var anterior = Limpar(request.Contexto);
        var cardapio = await leitor.LerAsync(cancellationToken);
        var lida = await interpretador.InterpretarAsync(request.Mensagem, anterior, cardapio, cancellationToken);

        if (lida.Intencao == Intencao.Reiniciar)
            return new RespostaAssistente(Redator.BoasVindas, [], Botoes.Iniciais, new ContextoConversa(), true);

        var contexto = Atualizar(anterior, lida);
        var resposta = Responder(lida, anterior, contexto, cardapio);

        if (lida.Evitados.Where(t => Alimentos.PodeConfirmarAusencia(t) && !cardapio.Any(p => p.Leva(t))).ToList()
            is { Count: > 0 } foraDoCadastro)
            resposta = resposta with { Texto = resposta.Texto + redator.ForaDoCadastro(foraDoCadastro) };

        // Quem falou em alergia vê o aviso sempre que houver pizzas na resposta.
        if (contexto.Alergia && !resposta.Texto.Contains(Redator.AvisoDeAlergia) && resposta.Pizzas.Count > 0)
            resposta = resposta with { Texto = $"{resposta.Texto}\n{Redator.AvisoDeAlergia}" };

        return resposta with { Sugestoes = [.. resposta.Sugestoes.Append(Botoes.Reiniciar).Distinct()] };
    }

    private RespostaAssistente Responder(
        Interpretacao lida, ContextoConversa anterior, ContextoConversa contexto, IReadOnlyList<Pizza> cardapio)
    {
        // Só a mensagem atual conta como desejo em pedidos como "a mais barata" ou "surpreenda-me".
        var destaMensagem = contexto with { Desejados = lida.Desejados };

        switch (lida.Intencao)
        {
            case Intencao.VerCardapio:
                return VerCardapio(contexto, cardapio);

            case Intencao.Recomendar:
                var semPistas = contexto.Desejados.Count == 0 && contexto.Evitados.Count == 0 && contexto.Orcamento is null;
                if (semPistas && anterior.Aguardando != Pergunta.Preferencia)
                    return Montar("Deixa comigo! Me conta: do que você gosta, o que não pode ter ou quanto quer gastar?",
                        contexto with { Aguardando = Pergunta.Preferencia }, [], SugestoesDePreferencia(cardapio));
                return semPistas
                    ? Surpreender(contexto, cardapio)
                    : Recomendar(recomendador.Recomendar(cardapio, contexto), contexto, "Olha o que eu recomendo:");

            case Intencao.OutraOpcao:
                return Recomendar(recomendador.Recomendar(cardapio, contexto, contexto.Mostrados), contexto, "Tenho mais esta sugestão:");

            case Intencao.Economizar:
                var perguntar = contexto.Orcamento is null;
                var economia = Recomendar(recomendador.Economizar(cardapio, destaMensagem), destaMensagem, "Da menor para a maior, estas são as opções mais em conta:");
                return perguntar && economia.Pizzas.Count > 0
                    ? economia with
                    {
                        Texto = economia.Texto + "\nQuanto você quer gastar por pizza?",
                        Contexto = economia.Contexto with { Aguardando = Pergunta.Orcamento },
                        Sugestoes = [Botoes.MaisBarata, Botoes.Promocoes, Botoes.Surpreender]
                    }
                    : economia;

            case Intencao.MaisBarata:
                // "A mais barata" não depende do orçamento dito antes.
                var semLimite = destaMensagem with { Orcamento = lida.Orcamento };
                var barata = recomendador.MaisBarata(cardapio, semLimite);
                var maisBarata = Recomendar(barata, semLimite, barata.Pizzas.Count > 1 ? "Estas empatam no menor preço:" : "A mais barata é esta:");
                return maisBarata with { Contexto = maisBarata.Contexto with { Orcamento = contexto.Orcamento } };

            case Intencao.Promocoes:
                return Promocoes(destaMensagem, cardapio);

            case Intencao.Surpreender:
                return Surpreender(destaMensagem, cardapio);

            case Intencao.Ingredientes or Intencao.Preco:
                // "O que vem nela?" fala da última pizza mostrada.
                var pizza = cardapio.FirstOrDefault(p => p.Id == (lida.ProdutoId ?? contexto.Mostrados.LastOrDefault()));
                if (pizza is null) return VerCardapio(contexto, cardapio);
                return Montar(lida.Intencao == Intencao.Preco ? redator.Preco(pizza) : redator.Ingredientes(pizza),
                    contexto, pizza.Oferta is null ? [] : [pizza], [Botoes.Outra, Botoes.Cardapio, Botoes.Surpreender]);

            case Intencao.Alergia:
                return Alergia(lida, contexto, cardapio);

            case Intencao.FazerPedido:
                return Montar("Ainda não faço pedidos por aqui, mas ajudo você a escolher. Depois, é só pedir à equipe do DoForno.",
                    contexto, [], [Botoes.Recomendar, Botoes.Cardapio, Botoes.Promocoes]);

            case Intencao.FalarComEquipe:
                return Montar("Não tenho essa informação. A equipe do DoForno pode responder. Posso ajudar você a escolher a pizza!",
                    contexto, [], [Botoes.Recomendar, Botoes.Cardapio]);

            case Intencao.Identidade:
                return Montar("Sou o Xau, um assistente virtual. Não sou uma pessoa, mas conheço bem o cardápio do DoForno!",
                    contexto, [], Botoes.Iniciais);

            case Intencao.Saudacao:
                return Montar("Oi! Que bom ter você aqui. O que vai ser hoje?", contexto, [], Botoes.Iniciais);

            case Intencao.Ajuda:
                return Montar("Posso mostrar o cardápio, os preços e as promoções, e recomendar pizzas pelo seu gosto e orçamento. "
                    + "Experimente: “quero frango sem cebola por até 50 reais”.", contexto, [], Botoes.Iniciais);

            case Intencao.Agradecimento:
                return Montar("Por nada! Se bater a dúvida de novo, é só chamar.", contexto, [], [Botoes.Surpreender, Botoes.Cardapio]);

            case Intencao.Despedida:
                return Montar("Até mais! Bom apetite! 🍕", contexto, [], [Botoes.Cardapio]);

            default:
                return Montar(redator.NaoEntendi(contexto.NaoEntendidas), contexto, [],
                    [Botoes.Recomendar, Botoes.Cardapio, Botoes.Surpreender]);
        }
    }

    private RespostaAssistente VerCardapio(ContextoConversa contexto, IReadOnlyList<Pizza> cardapio)
    {
        var disponiveis = cardapio.Where(p => p.Oferta is not null).ToList();
        if (disponiveis.Count == 0) return Montar(Redator.CardapioVazio, contexto, [], [Botoes.Cardapio]);

        var texto = Redator.Filtros(contexto).Length == 0
            ? "Este é o nosso cardápio. Toque em “Ver pizza” para conhecer os detalhes."
            : "Este é o cardápio completo, sem as suas preferências. Para aplicá-las, peça uma recomendação.";
        // Mostrar tudo não conta como sugestão: o "Surpreenda-me" continua livre para sortear.
        return Montar(texto, contexto, disponiveis, [Botoes.Recomendar, Botoes.Economizar, Botoes.Surpreender], lembrar: false);
    }

    private RespostaAssistente Recomendar(Selecao selecao, ContextoConversa contexto, string abertura)
    {
        string[] sugestoes = selecao.Situacao switch
        {
            Situacao.Atende when selecao.Pizzas.Count == 1 => [Botoes.Ingredientes, Botoes.Outra, Botoes.Surpreender],
            Situacao.Atende or Situacao.Parcial => [Botoes.MaisBarata, Botoes.Surpreender, Botoes.Promocoes],
            Situacao.SemODesejo or Situacao.AcimaDoOrcamento => [Botoes.MaisBarata, Botoes.Surpreender, Botoes.Cardapio],
            _ => [Botoes.Cardapio]
        };
        return Montar(redator.Recomendacao(selecao, contexto, abertura), contexto, selecao.Pizzas, sugestoes);
    }

    private RespostaAssistente Surpreender(ContextoConversa contexto, IReadOnlyList<Pizza> cardapio)
    {
        var resposta = Recomendar(recomendador.Surpreender(cardapio, contexto), contexto, "Rufem os tambores… minha escolha para você é esta!");
        return resposta.Pizzas.Count == 0 ? resposta
            : resposta with { Sugestoes = [Botoes.Surpreender, Botoes.Ingredientes, Botoes.Cardapio] };
    }

    private RespostaAssistente Promocoes(ContextoConversa contexto, IReadOnlyList<Pizza> cardapio)
    {
        if (!cardapio.Any(p => p.Oferta?.Promocao is not null))
            return Montar("Não há promoções ativas no momento. Posso mostrar as opções mais em conta!",
                contexto, [], [Botoes.Economizar, Botoes.MaisBarata, Botoes.Cardapio]);

        var selecao = recomendador.EmPromocao(cardapio, contexto);
        return selecao.Situacao is Situacao.Atende or Situacao.Parcial
            ? Montar(redator.Recomendacao(selecao, contexto, "Estas estão em promoção agora:"), contexto, selecao.Pizzas,
                [Botoes.MaisBarata, Botoes.Surpreender, Botoes.Cardapio])
            : Montar("Há promoções ativas, mas nenhuma atende às suas preferências. Posso recomendar outra pizza!",
                contexto, [], [Botoes.Recomendar, Botoes.Economizar, Botoes.Cardapio]);
    }

    private RespostaAssistente Alergia(Interpretacao lida, ContextoConversa contexto, IReadOnlyList<Pizza> cardapio)
    {
        if (lida.Evitados.Count == 0)
            return Montar(lida.Alergia
                    ? $"Obrigado por avisar. A que ingrediente?\n{Redator.AvisoDeAlergia}"
                    : $"Não tenho essa informação no cadastro.\n{Redator.AvisoDeAlergia}",
                contexto, [], [Botoes.Cardapio]);

        var selecao = recomendador.Recomendar(cardapio, contexto);
        var resposta = Recomendar(selecao, contexto, "Pelos ingredientes cadastrados, estas são as opções:");
        return resposta with { Texto = $"{resposta.Texto}\n{Redator.AvisoDeAlergia}" };
    }

    // Só oferece preferências que têm pizza à venda.
    private static List<string> SugestoesDePreferencia(IReadOnlyList<Pizza> cardapio)
    {
        var aVenda = cardapio.Where(p => p.Oferta is not null).ToList();
        var sugestoes = new List<string>();
        if (aVenda.Any(p => p.Leva(Alimentos.Queijo))) sugestoes.Add(Botoes.Queijo);
        if (aVenda.Any(p => p.Leva("frango"))) sugestoes.Add(Botoes.Frango);
        if (aVenda.Any(p => p.RespeitaRestricoes([Alimentos.Carne]))) sugestoes.Add(Botoes.SemCarne);
        return [.. sugestoes, Botoes.Economizar, Botoes.Surpreender];
    }

    private static RespostaAssistente Montar(
        string texto, ContextoConversa contexto, IReadOnlyList<Pizza> pizzas, IReadOnlyList<string> sugestoes, bool lembrar = true)
    {
        if (lembrar && pizzas.Count > 0)
        {
            var ids = pizzas.Select(p => p.Id).ToList();
            contexto = contexto with { Mostrados = [.. contexto.Mostrados.Except(ids).Concat(ids).TakeLast(20)] };
        }
        return new RespostaAssistente(texto, [.. pizzas.Select(p => p.Oferta!)], sugestoes, contexto, false);
    }

    /// <summary>
    /// Junta o que já se sabia com a nova mensagem. Restrições se acumulam; um desejo
    /// ou orçamento novo substitui o antigo. O pedido mais recente vence.
    /// </summary>
    private static ContextoConversa Atualizar(ContextoConversa anterior, Interpretacao lida) => anterior with
    {
        Orcamento = lida.Orcamento ?? anterior.Orcamento,
        Evitados = [.. anterior.Evitados.Except(lida.Desejados).Union(lida.Evitados).TakeLast(20)],
        Desejados = [.. (lida.Desejados.Count > 0 ? lida.Desejados : anterior.Desejados.Except(lida.Evitados)).Take(20)],
        Alergia = anterior.Alergia || lida.Alergia,
        Aguardando = Pergunta.Nenhuma,
        NaoEntendidas = lida.Intencao == Intencao.Desconhecida ? anterior.NaoEntendidas + 1 : 0
    };

    // O contexto vem do navegador: aceita somente palavras curtas, no formato que o próprio Xau gera.
    private static ContextoConversa Limpar(ContextoConversa? contexto)
    {
        if (contexto is null) return new ContextoConversa();
        return contexto with
        {
            Desejados = Termos(contexto.Desejados),
            Evitados = Termos(contexto.Evitados),
            Mostrados = contexto.Mostrados ?? [],
            NaoEntendidas = Math.Min(contexto.NaoEntendidas, 100)
        };

        static List<string> Termos(IReadOnlyList<string>? termos) =>
            [.. (termos ?? []).Where(t => t is { Length: > 1 and <= 80 }
                && t.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == ' ')).Distinct()];
    }
}
