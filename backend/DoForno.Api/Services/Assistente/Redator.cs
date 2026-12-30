using System.Globalization;
using DoForno.Api.DTOs;

namespace DoForno.Api.Services.Assistente;

/// <summary>
/// Escreve as frases do Xau. Só recebe decisões já tomadas: não consulta o banco nem escolhe pizzas.
/// </summary>
public class Redator
{
    public const string BoasVindas =
        "Olá! Eu sou o Xau, assistente virtual do DoForno!\nTá na dúvida do que pedir? Deixa comigo! 🍕";
    public const string AvisoDeAlergia =
        "Importante: não posso garantir a ausência de alérgenos nem de contato com outros ingredientes no preparo. "
        + "Confirme com a equipe antes de pedir.";

    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

    public static string Dinheiro(decimal valor) => valor.ToString("C", Brasil);

    /// <summary>Exemplo: "sem carne, sem cebola e até R$ 50,00 por pizza".</summary>
    public static string Filtros(ContextoConversa contexto)
    {
        var partes = contexto.Evitados.Select(t => "sem " + Acentuar(t)).ToList();
        if (contexto.Orcamento is { } valor) partes.Add($"até {Dinheiro(valor)} por pizza");
        return Lista(partes);
    }

    public string Recomendacao(Selecao selecao, ContextoConversa contexto, string abertura)
    {
        var filtros = Filtros(contexto);
        var desejo = Lista([.. contexto.Desejados.Select(Acentuar)]);

        return selecao.Situacao switch
        {
            Situacao.Atende => filtros.Length == 0 ? abertura
                : $"{abertura}\nConsiderei: {filtros}.",
            Situacao.Parcial => $"Não encontrei uma pizza que junte {desejo}, mas estas têm parte do que você pediu:"
                + (filtros.Length == 0 ? "" : $"\nConsiderei: {filtros}."),
            Situacao.SemODesejo => $"{PorQueNao(selecao.Desejada, contexto, desejo)} "
                + (filtros.Length == 0 ? "Que tal uma destas?" : $"Estas atendem ao resto do seu pedido ({filtros}):"),
            Situacao.AcimaDoOrcamento => SemOrcamento(selecao, contexto),
            Situacao.RestricoesSemOpcao => $"Nenhuma das nossas pizzas atende a este pedido: {Lista([.. contexto.Evitados.Select(t => "sem " + Acentuar(t))])}. "
                + "A equipe pode dizer se dá para adaptar alguma. Se preferir, reinicie o atendimento para mudar as preferências.",
            Situacao.NaoConfirmavel => "Não tenho informações suficientes para confirmar "
                + $"{Lista([.. contexto.Evitados.Select(t => "“sem " + Acentuar(t) + "”")])}. Consulte a equipe antes de escolher.",
            _ => CardapioVazio
        };
    }

    public const string CardapioVazio =
        "No momento não encontrei pizzas disponíveis. Tente de novo daqui a pouco ou fale com a equipe.";

    private static string SemOrcamento(Selecao selecao, ContextoConversa contexto)
    {
        var semOrcamento = Filtros(contexto with { Orcamento = null });
        var complemento = semOrcamento.Length == 0 ? "" : $" {semOrcamento}";
        return $"Não encontrei pizza{complemento} por até {Dinheiro(contexto.Orcamento!.Value)}. "
            + $"A opção{complemento} de menor preço custa {Dinheiro(selecao.Pizzas[0].Oferta!.Preco)}:";
    }

    private static string PorQueNao(Pizza? desejada, ContextoConversa contexto, string desejo)
    {
        if (desejada is null) return $"Não encontrei pizza com {desejo} no nosso cardápio.";
        if (desejada.Oferta is null) return $"A {desejada.Nome} está indisponível no momento.";
        if (!desejada.RespeitaRestricoes(contexto.Evitados))
        {
            var conflito = contexto.Evitados.Where(desejada.Leva).Select(Acentuar).ToList();
            return conflito.Count == 0
                ? $"Não tenho os ingredientes da {desejada.Nome} para confirmar o seu pedido."
                : $"A {desejada.Nome} leva {Lista(conflito)}. A equipe pode dizer se dá para retirar.";
        }
        return $"A {desejada.Nome} custa {Dinheiro(desejada.Oferta.Preco)} e passa do seu limite.";
    }

    /// <summary>Avisa sobre um termo que não existe no cadastro, em vez de ignorá-lo.</summary>
    public string ForaDoCadastro(IReadOnlyList<string> termos) =>
        $"\nNão encontrei {Lista([.. termos.Select(Acentuar)])} entre os ingredientes cadastrados. Na dúvida, confirme com a equipe.";

    public string Ingredientes(Pizza pizza) => pizza.Ingredientes.Count == 0
        ? $"Ainda não tenho os ingredientes da {pizza.Nome}. A equipe pode informar."
        : $"Ingredientes da {pizza.Nome}: {Lista([.. pizza.Ingredientes.Select(i => i.ToLower(Brasil))])}.";

    public string Preco(Pizza pizza)
    {
        if (pizza.Oferta is not { } oferta) return $"A {pizza.Nome} está indisponível no momento.";
        var tamanho = $"{oferta.Tamanho}, {oferta.Fatias} fatias";
        var valor = Dinheiro(oferta.Preco);
        var frase = oferta.TemOutrosTamanhos
            ? $"A {pizza.Nome} custa a partir de {valor} ({tamanho})."
            : $"A {pizza.Nome} ({tamanho}) custa {valor}.";
        return oferta.Promocao is null ? frase
            : $"{frase} O preço já considera a promoção “{oferta.Promocao}”; sem ela, seria {Dinheiro(oferta.PrecoOriginal!.Value)}.";
    }

    /// <summary>As respostas mudam a cada mensagem seguida que o Xau não entende.</summary>
    public string NaoEntendi(int vezes) => ((vezes - 1) % 3) switch
    {
        0 => "Não entendi essa, mas quero ajudar! Me diga um sabor, um ingrediente que você não gosta ou quanto quer gastar.",
        1 => "Ainda não peguei. Tente algo como “quero frango por até 50 reais” ou “sem cebola”.",
        _ => "Esse assunto está fora do que eu sei. A equipe pode ajudar melhor. Se quiser escolher uma pizza, use os botões abaixo."
    };

    private static string Lista(IReadOnlyList<string> itens) => itens.Count switch
    {
        0 => "",
        1 => itens[0],
        _ => $"{string.Join(", ", itens.Take(itens.Count - 1))} e {itens[^1]}"
    };

    // Os termos são guardados sem acento; estes voltam à grafia certa na resposta.
    private static string Acentuar(string termo) => termo switch
    {
        "parmesao" => "parmesão", "manjericao" => "manjericão", "oregano" => "orégano", "gluten" => "glúten",
        "camarao" => "camarão", "pimentao" => "pimentão", "brocolis" => "brócolis", "rucula" => "rúcula",
        "acucar" => "açúcar", "amendoa" => "amêndoa", Alimentos.Picante => "ingrediente picante",
        _ => termo
    };
}
