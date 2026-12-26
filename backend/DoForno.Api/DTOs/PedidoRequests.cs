using System.ComponentModel.DataAnnotations;
using DoForno.Api.Models;

namespace DoForno.Api.DTOs;

/// <summary>Dados para criar um pedido. Preços não são aceitos: a API usa os do cardápio.</summary>
public class CriarPedidoRequest : IValidatableObject
{
    /// <summary>Mesa, balcão ou nome. Exemplo: Mesa 8.</summary>
    [Required(ErrorMessage = "Informe a identificação do pedido.")]
    [StringLength(35, ErrorMessage = "A identificação deve ter até 35 caracteres.")]
    public string Identificacao { get; init; } = "";

    /// <summary>Exemplo: Sem cebola.</summary>
    [StringLength(90, ErrorMessage = "A observação deve ter até 90 caracteres.")]
    public string? Observacao { get; init; }

    [Required(ErrorMessage = "Informe os itens do pedido.")]
    [MinLength(1, ErrorMessage = "O pedido precisa ter pelo menos um item.")]
    [MaxLength(20, ErrorMessage = "O pedido pode ter até 20 itens diferentes.")]
    public List<ItemPedidoRequest> Itens { get; init; } = [];

    // Executado depois das validações acima, para regras que envolvem mais de um campo.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Itens.Any(i => i is null))
        {
            yield return new ValidationResult("Há um item vazio no pedido.", [nameof(Itens)]);
        }
        else if (Itens.DistinctBy(i => (i.ProdutoId, i.TamanhoId)).Count() != Itens.Count)
        {
            yield return new ValidationResult(
                "Há itens repetidos. Some as quantidades em um único item.", [nameof(Itens)]);
        }
    }
}

/// <summary>Produto, tamanho e quantidade pedidos.</summary>
public class ItemPedidoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Informe o produto.")]
    public int ProdutoId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "Informe o tamanho.")]
    public int TamanhoId { get; init; }

    [Range(1, Pedido.QuantidadeMaxima, ErrorMessage = "A quantidade deve estar entre 1 e 20.")]
    public int Quantidade { get; init; }
}

/// <summary>Mudança de status, com o status que o usuário está vendo na tela.</summary>
public class AlterarStatusRequest
{
    /// <summary>Se for diferente do status real, outra pessoa já alterou o pedido.</summary>
    [Required(ErrorMessage = "Informe o status atual.")]
    [EnumDataType(typeof(StatusPedido), ErrorMessage = "Status atual inválido.")]
    public StatusPedido? StatusAtual { get; init; }

    /// <summary>NaFila, EmPreparo, Pronto ou Entregue. Para cancelar, use o endpoint de cancelamento.</summary>
    [Required(ErrorMessage = "Informe o novo status.")]
    [AllowedValues(StatusPedido.NaFila, StatusPedido.EmPreparo, StatusPedido.Pronto, StatusPedido.Entregue,
        ErrorMessage = "Use NaFila, EmPreparo, Pronto ou Entregue. Para cancelar, use o endpoint de cancelamento.")]
    public StatusPedido? NovoStatus { get; init; }
}

/// <summary>Cancelamento, com o status que o usuário está vendo na tela.</summary>
public class CancelarPedidoRequest
{
    /// <summary>Se for diferente do status real, outra pessoa já alterou o pedido.</summary>
    [Required(ErrorMessage = "Informe o status atual.")]
    [EnumDataType(typeof(StatusPedido), ErrorMessage = "Status atual inválido.")]
    public StatusPedido? StatusAtual { get; init; }
}

/// <summary>Filtro e página da listagem.</summary>
public class ListarPedidosRequest
{
    /// <summary>Opcional. Mostra somente os pedidos neste status.</summary>
    public StatusPedido? Status { get; init; }

    [Range(1, 100_000, ErrorMessage = "A página deve estar entre 1 e 100000.")]
    public int Pagina { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "O tamanho da página deve estar entre 1 e 100.")]
    public int TamanhoPagina { get; init; } = 50;
}
