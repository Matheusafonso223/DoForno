using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DoForno.Api.Data;

/// <summary>
/// O MySQL não guarda o fuso das datas. Ao ler, marca o valor como UTC,
/// para que o JSON leve o "Z" e o navegador converta corretamente.
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    valor => valor,
    valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc));
