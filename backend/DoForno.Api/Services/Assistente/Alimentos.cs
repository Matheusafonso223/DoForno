namespace DoForno.Api.Services.Assistente;

/// <summary>
/// Vocabulário de comida. Serve só para entender o cliente: o que cada pizza leva vem sempre do banco.
/// </summary>
public static class Alimentos
{
    // Grupos: valem para vários ingredientes de uma vez.
    public const string Carne = "carne";
    public const string Lactose = "lactose";
    public const string Queijo = "queijo";
    public const string Picante = "picante";

    // Outras formas de escrever a mesma coisa.
    private static readonly Dictionary<string, string> Variacoes = new()
    {
        ["mucarela"] = "mussarela", ["mozarela"] = "mussarela", ["mozzarella"] = "mussarela", ["muzzarela"] = "mussarela",
        ["mozarella"] = "mussarela", ["mussarella"] = "mussarela",
        ["catupiri"] = "catupiry", ["requeijao"] = "catupiry", ["galinha"] = "frango",
        ["calabreza"] = "calabresa", ["linguica"] = "calabresa", ["basilico"] = "manjericao",
        ["margherita"] = "marguerita", ["margarita"] = "marguerita", ["margerita"] = "marguerita", ["marguerite"] = "marguerita",
        ["leite"] = Lactose, ["laticinio"] = Lactose, ["lacteo"] = Lactose,
        ["apimentada"] = Picante, ["apimentado"] = Picante, ["ardida"] = Picante, ["ardido"] = Picante,
        ["trigo"] = "gluten", ["noz"] = "nozes", ["cogumelo"] = "champignon", ["champinhom"] = "champignon"
    };

    private static readonly HashSet<string> Queijos =
        [Queijo, "mussarela", "parmesao", "provolone", "gorgonzola", "catupiry", "cheddar", "ricota", "brie", "gruyere"];

    /// <summary>Alérgenos comuns que o cadastro de ingredientes não permite descartar.</summary>
    private static readonly HashSet<string> SemConfirmacao =
        ["gluten", "ovo", "soja", "amendoim", "castanha", "nozes", "amendoa", "gergelim", "acucar"];

    // Pedidos comuns em pizzarias. Reconhecê-los permite responder "não temos" em vez de "não entendi".
    private static readonly HashSet<string> Comuns =
    [
        "bacon", "presunto", "atum", "camarao", "palmito", "milho", "ervilha", "azeitona", "pimentao", "brocolis",
        "rucula", "champignon", "pepperoni", "salame", "lombo", "peixe", "anchova", "alho", "pimenta", "chocolate",
        "abacaxi", "cheddar", "ricota", "abobrinha", "berinjela", "escarola", "peru", "strogonoff", "portuguesa"
    ];

    private static readonly HashSet<string> PalavrasVazias = ["de", "da", "do", "com", "e", "em", "a", "o", "ao", "quatro"];

    public static bool PodeConfirmarAusencia(string termo) => !SemConfirmacao.Contains(termo);

    public static bool EhQueijo(string palavra) => Queijos.Contains(palavra);

    /// <summary>Forma única de uma palavra: "Muçarelas" vira "mussarela".</summary>
    public static string Canonico(string palavra)
    {
        var singular = Normalizador.Singular(palavra);
        return Variacoes.GetValueOrDefault(singular, singular);
    }

    /// <summary>Palavras significativas de um nome do cadastro.</summary>
    public static HashSet<string> PalavrasDoNome(string nome) =>
        [.. Normalizador.Palavras(nome).Select(Canonico).Where(p => p.Length > 1 && !PalavrasVazias.Contains(p))];

    /// <summary>Reconhece um alimento, tolerando um erro de digitação em palavras longas do cardápio.</summary>
    public static string? Reconhecer(string palavra, IReadOnlySet<string> doCardapio)
    {
        var termo = Canonico(palavra);
        if (termo is Carne or Lactose or Queijo or Picante || doCardapio.Contains(termo)
            || Comuns.Contains(termo) || SemConfirmacao.Contains(termo)) return termo;

        return termo.Length < 6 ? null : doCardapio.FirstOrDefault(p => p.Length >= 6 && UmErro(termo, p));
    }

    // Uma letra trocada, sobrando ou faltando.
    private static bool UmErro(string a, string b)
    {
        if (a.Length > b.Length) (a, b) = (b, a);
        if (b.Length - a.Length > 1) return false;
        var i = 0;
        while (i < a.Length && a[i] == b[i]) i++;
        return a.Length == b.Length
            ? a.AsSpan(i + 1).SequenceEqual(b.AsSpan(i + 1))
            : a.AsSpan(i).SequenceEqual(b.AsSpan(i + 1));
    }
}
