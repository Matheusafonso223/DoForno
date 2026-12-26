using System.Text.Json.Serialization;

namespace DoForno.Api.Models;

/// <summary>Situação do pedido. No JSON e no banco aparece como texto.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<StatusPedido>))]
public enum StatusPedido
{
    NaFila,
    EmPreparo,
    Pronto,
    Entregue,
    Cancelado
}
