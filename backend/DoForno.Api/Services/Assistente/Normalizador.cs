using System.Globalization;
using System.Text;

namespace DoForno.Api.Services.Assistente;

/// <summary>Deixa textos comparáveis: "MUÇARELA!" e "mucarela" ficam iguais.</summary>
public static class Normalizador
{
    /// <summary>Minúsculas, sem acentos e com espaços simples. Mantém a pontuação.</summary>
    public static string SemAcentos(string texto)
    {
        var limpo = new StringBuilder(texto.Length);
        foreach (var letra in texto.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letra) == UnicodeCategory.NonSpacingMark) continue;
            limpo.Append(char.IsWhiteSpace(letra) || char.IsControl(letra) ? ' ' : letra);
        }
        return string.Join(' ', limpo.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Separa em palavras. A vírgula vira "," e o fim de frase vira ".", porque ajudam
    /// a saber até onde vai um "não gosto de". O resto da pontuação e os emojis somem.
    /// </summary>
    public static List<string> Palavras(string texto)
    {
        var separado = new StringBuilder();
        foreach (var letra in SemAcentos(texto))
        {
            if (char.IsAsciiLetterOrDigit(letra)) separado.Append(letra);
            else if (letra == ',') separado.Append(" , ");
            else if (letra is '.' or ';' or '!' or '?') separado.Append(" . ");
            else separado.Append(' ');
        }
        return [.. separado.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)];
    }

    /// <summary>Forma singular aproximada: "cebolas" vira "cebola" e "camarões", "camarao".</summary>
    public static string Singular(string palavra) =>
        palavra.Length > 4 && palavra.EndsWith("oes") ? palavra[..^3] + "ao"
        : palavra.Length > 3 && palavra.EndsWith('s') && !palavra.EndsWith("is") ? palavra[..^1]
        : palavra;
}
