namespace DoForno.Api.Services;

/// <summary>
/// Conversões entre o horário de Brasília, usado pela pizzaria, e o UTC, usado no banco.
/// O dia da pizzaria não vira na mesma hora que o dia em UTC.
/// </summary>
public static class HorarioDeBrasilia
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>Início e fim, em UTC, do dia atual em Brasília.</summary>
    public static (DateTime InicioUtc, DateTime FimUtc) Hoje(TimeProvider relogio)
    {
        var hoje = TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), Fuso).Date;
        return (ParaUtc(hoje), ParaUtc(hoje.AddDays(1)));
    }

    public static DateTime ParaUtc(DateTime emBrasilia) => TimeZoneInfo.ConvertTimeToUtc(emBrasilia, Fuso);

    /// <summary>O resultado não carrega fuso: no JSON sai como "2026-12-30T18:00:00".</summary>
    public static DateTime DeUtc(DateTime utc) => DateTime.SpecifyKind(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso), DateTimeKind.Unspecified);
}
