using System.Globalization;
using System.Text.RegularExpressions;
using DoForno.Api.DTOs;

namespace DoForno.Api.Services.Assistente;

/// <summary>Entende as mensagens com palavras-chave e regras, sem serviços externos.</summary>
public class InterpretadorPorRegras : IInterpretador
{
    // Testadas de cima para baixo: a primeira que combinar vence.
    private static readonly (Intencao Intencao, Regex Regra)[] Regras =
    [
        (Intencao.Reiniciar, R(@"\b(reinici\w*|recomec\w*|zerar|comecar de novo|limpar (a )?conversa|nova conversa)\b")),
        (Intencao.FalarComEquipe, R(@"\b((re)?tirar|trocar|substituir|adicionar|meio a meio|metade|borda|bebidas?|refri\w*|coca|sucos?|cervejas?|sobremesas?|doces?)\b")),
        (Intencao.Surpreender, R(@"\b(surpre\w+|aleatori\w+|sorte\w*|qualquer (uma|um|pizza)|tanto faz|voce escolhe|escolh[ae] (por|pra) mim)\b")),
        (Intencao.Promocoes, R(@"\b(promo\w*|descontos?|ofertas?|cupom|cupons)\b")),
        (Intencao.MaisBarata, R(@"\b(mais (barat\w+|em conta)|menor (preco|valor)|menos car\w+)\b")),
        (Intencao.Economizar, R(@"\b(econom\w+|barat\w+|gastar pouco|pouco dinheiro|pouca grana|em conta)\b")),
        (Intencao.Ingredientes, R(@"\b(ingredientes?|composicao|recheio|o que (e que |voces |vcs )?(tem|vem|leva|vai)|(e|sao) feit[ao]s?|descricao)\b")),
        (Intencao.Preco, R(@"\b(quanto (e|custa|fica|sai|ta|esta)|precos?|valor(es)?|custa)\b")),
        (Intencao.OutraOpcao, R(@"\b(outr[ao]s?|mais (opcoes|sugestoes|uma)|diferente)\b")),
        (Intencao.VerCardapio, R(@"\b(cardapio|menu|sabor(es)?|opcoes|(quais|que) pizzas?|todas as pizzas|mais car[ao]s?)\b")),
        (Intencao.Recomendar, R(@"\b(recomend\w+|suge\w+|indica\w*|indique|duvida|o que (eu )?(pedir|peco|comer)|ajud\w+ a escolher|nao sei|com fome|melhor(es)? pizzas?)\b")),
        (Intencao.FazerPedido, R(@"\b((fazer|finalizar|fechar|anotar|faz) (um |o |meu )?pedido|(quero|queria|posso|como|gostaria de) (eu )?(pedir|peco|comprar)|comprar|carrinho|status|meu pedido)\b")),
        (Intencao.FalarComEquipe, R(@"\b(entreg\w+|delivery|frete|horarios?|abert[ao]s?|abre\w*|fecha\w*|endereco|onde (fica\w*|voces)|telefone|whats\w*|pagamento|pagar|pix|cartao|reserv\w+|atendente|humano|equipe|garcom|reclama\w+)\b")),
        (Intencao.Recomendar, R(@"\b((quero|queria|uma|me ve) (uma )?pizza|somos \w+)\b")),
        (Intencao.Identidade, R(@"\b(quem (e|eh) (voce|vc)|seu nome|(voce|vc) (e|eh) (um |uma )?(robo|bot|ia|humano|pessoa|real))\b")),
        (Intencao.Ajuda, R(@"\b(ajud\w+|o que voce (faz|sabe)|como funciona|socorro)\b")),
        (Intencao.Agradecimento, R(@"\b(obrigad\w+|valeu|agradec\w+|vlw|brigad\w+)\b")),
        (Intencao.Despedida, R(@"\b(tchau|ate (mais|logo|breve)|adeus|falou)\b")),
        (Intencao.Saudacao, R(@"\b(oi+e?|ola|opa|bom dia|boa (tarde|noite)|e ai|eai|hey|hello)\b"))
    ];

    // Depois destas expressões vem algo que o cliente não quer.
    private static readonly string[][] Negacoes =
    [
        .. new[]
        {
            "sem", "zero", "nem", "exceto", "tirando", "odeio", "detesto", "evito", "evitar", "nada de", "menos",
            "nao gosto", "nao curto", "nao como", "nao quero", "nao posso", "nao suporto", "nao pode ter", "nao tenha", "nao tem", "nao leva", "nao vem", "nao va", "nao seja", "nao tem que ter",
            "alergia", "alergico", "alergica", "intolerancia", "intolerante"
        }.Select(n => n.Split(' '))
    ];

    private static readonly HashSet<string> Ligacoes =
        ["a", "o", "as", "os", "ao", "de", "da", "do", "e", "ou", "nem", "com", "comer", "que", "tenha", "tiver", "leve", "ter",
         "pizza", "pizzas", "nada", "nenhum", "nenhuma", "muito", "muita", "uma", "um", "ingrediente", "sabor", ","];

    // Encerram a parte negativa: "não gosto de cebola, mas quero frango".
    private static readonly HashSet<string> Encerram =
        [".", "mas", "porem", "quero", "prefiro", "gosto", "por", "ate", "tenho", "so", "gastar", "pagar", "passar", "para", "pra"];

    // "Sem pressa" não é um ingrediente.
    private static readonly HashSet<string> NaoSaoComida =
        ["pressa", "duvida", "dinheiro", "grana", "ideia", "fome", "problema", "graca", "querer", "tempo", "isso", "essa", "esse", "saber", "mais"];

    private const string Numero = @"(?<n>\d{1,6}(?:[.,]\d{1,2})?)(?![.,]?\d)\b";
    private const string NaoDinheiro = @"(?!\s*(fatias?|pessoas?|pizzas?|queijos?|pedacos?|minutos?|horas?|sabor\w*|anos?|amigos?|filhos?))";
    private const string Moeda = @"\s*(reais|real|contos?|pilas?|mangos?)\b";

    private static readonly Regex Faixa = R(@"\b(?:entre|de)\s+(?:r\$\s*)?\d+(?:[.,]\d{1,2})?(?:\s*reais)?\s+(?:e|a|ate)\s+(?:r\$\s*)?" + Numero + NaoDinheiro);
    private static readonly Regex Abaixo = R(@"\b(?:menos d[eo]|abaixo de|menor que|menos que)\s+(?:uns\s+)?(?:r\$\s*)?" + Numero + NaoDinheiro);
    private static readonly Regex NaoPassar = R(@"\bnao\b.{0,20}\b(?:mais d[eo]|mais que|passar? de)\s+(?:r\$\s*)?" + Numero + NaoDinheiro);
    private static readonly Regex Minimo = R(@"\b(?:mais de|acima de|a partir de|mais que)\s+(?:r\$\s*)?" + Numero);
    private static readonly Regex Limite = R(@"\b(?:ate|maximo|tenho|limite|orcamento|gastar|pagar|por|com|so|apenas)\s+(?:(?:de|e|eh|no|so|apenas|somente|uns|ate|maximo)\s+)*(?:r\$\s*)?" + Numero + NaoDinheiro);
    private static readonly Regex EmReais = R(@"(?:r\$\s*" + Numero + "|" + Numero + Moeda + ")");
    private static readonly Regex SoNumero = R(@"^\D{0,15}" + Numero + @"\D{0,10}$");
    private static readonly Regex Milhar = R(@"(\d)\.(\d{3})(?!\d)");

    private static readonly Dictionary<string, int> PorExtenso = new()
    {
        ["vinte"] = 20, ["trinta"] = 30, ["quarenta"] = 40, ["cinquenta"] = 50, ["sessenta"] = 60,
        ["setenta"] = 70, ["oitenta"] = 80, ["noventa"] = 90, ["cem"] = 100
    };
    private static readonly string[] Unidades = ["um", "dois", "tres", "quatro", "cinco", "seis", "sete", "oito", "nove"];
    private static readonly Regex NumeroPorExtenso =
        R($@"\b({string.Join('|', PorExtenso.Keys)})(?: e ({string.Join('|', Unidades)}))?\b");

    private static Regex R(string regra) => new(regra, RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public Task<Interpretacao> InterpretarAsync(
        string mensagem, ContextoConversa contexto, IReadOnlyList<Pizza> cardapio, CancellationToken cancellationToken)
        => Task.FromResult(Interpretar(mensagem, contexto, cardapio));

    private static Interpretacao Interpretar(string mensagem, ContextoConversa contexto, IReadOnlyList<Pizza> cardapio)
    {
        var palavras = JuntarNomes(Normalizador.Palavras(mensagem), cardapio);
        var texto = string.Join(' ', palavras);
        var (desejados, evitados, alergia) = LerPreferencias(palavras, cardapio);
        var orcamento = LerOrcamento(Normalizador.SemAcentos(mensagem), contexto.Aguardando);
        var produto = cardapio.FirstOrDefault(p => palavras.Contains(p.NomeNormalizado))
            ?? cardapio.FirstOrDefault(p => desejados.Any(p.NomeTem));

        var intencao = Regras.FirstOrDefault(r => r.Regra.IsMatch(texto)).Intencao;
        var temPreferencia = desejados.Count > 0 || evitados.Count > 0 || orcamento is not null;
        var citaAlergeno = palavras.Any(p => !Alimentos.PodeConfirmarAusencia(Alimentos.Canonico(p)));

        // "A Marguerita leva carne?" pergunta sobre a pizza; não é um pedido de carne.
        var nome = cardapio.Select(p => palavras.IndexOf(p.NomeNormalizado)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
        var perguntaDaPizza = nome >= 0 && evitados.Count == 0
            && palavras.FindIndex(nome, p => p is "tem" or "leva" or "vem" or "contem" or "vai") > nome;

        if (alergia || citaAlergeno)
        {
            // "Tem glúten?" e "sou alérgico" pedem a orientação de segurança, com ou sem outra pergunta.
            if (intencao is not Intencao.Reiniciar) intencao = Intencao.Alergia;
        }
        else if (perguntaDaPizza && intencao is Intencao.Desconhecida)
        {
            intencao = Intencao.Ingredientes;
        }
        else if (temPreferencia && intencao is not (Intencao.Reiniciar or Intencao.Surpreender or Intencao.Promocoes
            or Intencao.MaisBarata or Intencao.Economizar or Intencao.Ingredientes or Intencao.Preco or Intencao.OutraOpcao or Intencao.FalarComEquipe))
        {
            intencao = Intencao.Recomendar;
        }

        return new Interpretacao(intencao)
        {
            Orcamento = orcamento,
            // Perguntas não mudam o que o cliente quer.
            Desejados = intencao is Intencao.Ingredientes or Intencao.Preco or Intencao.FalarComEquipe ? [] : desejados,
            Evitados = evitados,
            Alergia = alergia,
            ProdutoId = produto?.Id
        };
    }

    // "quatro queijos" vira uma palavra só, para não ser confundido com o ingrediente "queijo".
    private static List<string> JuntarNomes(List<string> palavras, IReadOnlyList<Pizza> cardapio)
    {
        var resultado = palavras.Select(p => p == "4" ? "quatro" : p).ToList();
        foreach (var nome in cardapio.Select(p => p.NomeNormalizado).Where(n => n.Contains(' ')).OrderByDescending(n => n.Length))
        {
            var partes = nome.Split(' ');
            for (var i = 0; i + partes.Length <= resultado.Count; i++)
            {
                if (!Enumerable.Range(0, partes.Length).All(k =>
                    Alimentos.Canonico(resultado[i + k]) == Alimentos.Canonico(partes[k]))) continue;
                resultado.RemoveRange(i, partes.Length);
                resultado.Insert(i, nome);
            }
        }
        return resultado;
    }

    private static (List<string> Desejados, List<string> Evitados, bool Alergia) LerPreferencias(
        List<string> palavras, IReadOnlyList<Pizza> cardapio)
    {
        var doCardapio = cardapio.SelectMany(p => p.Palavras).ToHashSet();
        var nomes = cardapio.Select(p => p.NomeNormalizado).ToHashSet();
        string? Alimento(string palavra) => nomes.Contains(palavra) ? palavra : Alimentos.Reconhecer(palavra, doCardapio);

        var desejados = new List<string>();
        var evitados = new List<string>();
        var alergia = false;

        for (var i = 0; i < palavras.Count; i++)
        {
            var palavra = palavras[i];
            var negada = i > 0 && (palavras[i - 1] == "nao" || (i > 1 && palavras[i - 2] == "nao"));

            if (palavra.StartsWith("vegetarian") || palavra.StartsWith("vegan"))
            {
                if (negada) continue;
                evitados.Add(Alimentos.Carne);
                if (palavra.StartsWith("vegan")) evitados.Add(Alimentos.Lactose);
                continue;
            }
            if (palavra.StartsWith("celiac"))
            {
                evitados.Add("gluten");
                alergia = true;
                continue;
            }

            var negacao = Negacoes.FirstOrDefault(n =>
                i + n.Length <= palavras.Count && n.SequenceEqual(palavras.GetRange(i, n.Length)));
            if (negacao is null)
            {
                if (Alimento(palavra) is { } desejo && desejo != Alimentos.Lactose && Alimentos.PodeConfirmarAusencia(desejo))
                    desejados.Add(desejo);
                continue;
            }

            if (negacao[0].StartsWith("alergi") || negacao[0].StartsWith("intoleran"))
            {
                if (negada || (i > 0 && palavras[i - 1] == "sem")) continue; // "Não tenho alergia."
                alergia = true;
            }

            // Lê a lista que vem depois: "sem cebola, tomate e orégano".
            var achou = false;
            for (i += negacao.Length; i < palavras.Count; i++)
            {
                var atual = palavras[i];
                if (Alimento(atual) is { } evitado)
                {
                    evitados.Add(evitado);
                    achou = true;
                }
                else if (Encerram.Contains(atual) || (achou && atual == "com")) break;
                else if (Ligacoes.Contains(atual)) continue;
                else
                {
                    // Ingrediente que não conhecemos: guarda, para avisar o cliente em vez de ignorar.
                    if (!achou && (negacao[0] is "sem" or "alergia" or "alergico" or "alergica") && PareceComida(atual))
                        evitados.Add(Alimentos.Canonico(atual[..Math.Min(atual.Length, 40)]));
                    break;
                }
            }
            i--; // A palavra que encerrou a lista ainda precisa ser lida.
        }

        evitados = [.. evitados.Distinct()];
        return ([.. desejados.Distinct().Except(evitados)], evitados, alergia);
    }

    private static bool PareceComida(string palavra) =>
        palavra.Length > 2 && !char.IsDigit(palavra[0]) && !NaoSaoComida.Contains(palavra);

    private static decimal? LerOrcamento(string texto, Pergunta aguardando)
    {
        texto = Milhar.Replace(texto, "$1$2");
        texto = NumeroPorExtenso.Replace(texto, m =>
            (PorExtenso[m.Groups[1].Value] + Array.IndexOf(Unidades, m.Groups[2].Value) + 1).ToString(CultureInfo.InvariantCulture));

        if (Valor(Faixa.Match(texto)) is { } teto) return teto;
        if (Valor(NaoPassar.Match(texto)) is { } naoPassar) return naoPassar;
        if (Valor(Abaixo.Match(texto)) is { } abaixo) return abaixo - 0.01m;
        if (Minimo.IsMatch(texto)) return null; // "Mais de 50 reais" não é um limite.
        if (Valor(EmReais.Match(texto)) is { } emReais) return emReais;

        // Sem "reais" por perto, números pequenos costumam ser outra coisa: "tenho 2 filhos".
        if (Valor(Limite.Match(texto)) is { } limite and >= 10) return limite;
        if (Valor(SoNumero.Match(texto)) is { } solto and >= 10
            && (aguardando == Pergunta.Orcamento || Regex.IsMatch(texto, @"^[\d.,\s]+$"))) return solto;
        return null;

        static decimal? Valor(Match achado) =>
            achado.Success && decimal.TryParse(achado.Groups["n"].Value.Replace(',', '.'),
                NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor) && valor is > 0.01m and <= 100000
                ? valor : null;
    }
}
