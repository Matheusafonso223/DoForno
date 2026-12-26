namespace DoForno.Api.Services;

/// <summary>
/// Início e fim, em UTC, do dia atual no horário de Brasília. Necessário porque
/// o dia da pizzaria não vira na mesma hora que o dia em UTC, usado no banco.
/// </summary>
public static class DiaDeBrasilia
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static (DateTime InicioUtc, DateTime FimUtc) Hoje(TimeProvider relogio)
    {
        var hoje = TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), Fuso).Date;
        return (TimeZoneInfo.ConvertTimeToUtc(hoje, Fuso),
            TimeZoneInfo.ConvertTimeToUtc(hoje.AddDays(1), Fuso));
    }
}
