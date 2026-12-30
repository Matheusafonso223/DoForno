using System.Text.Json.Serialization;

namespace DoForno.Api.Models;

[JsonConverter(typeof(JsonStringEnumConverter<TipoDesconto>))]
public enum TipoDesconto
{
    /// <summary>Desconto em porcentagem. Exemplo: 10 significa 10%.</summary>
    Percentual,

    /// <summary>Desconto em reais. Exemplo: 5 significa R$ 5,00.</summary>
    ValorFixo
}
