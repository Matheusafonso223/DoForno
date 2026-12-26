using DoForno.Api.Errors;

namespace DoForno.Api.Models;

/// <summary>
/// Pedido e suas regras. Os "private set" impedem que outra parte do código
/// mude o status ou o valor sem passar pelas validações daqui.
/// </summary>
public class Pedido
{
    public const int QuantidadeMaxima = 20;

    // Único lugar que define os caminhos permitidos entre os status.
    private static readonly Dictionary<StatusPedido, StatusPedido[]> Transicoes = new()
    {
        [StatusPedido.NaFila] = [StatusPedido.EmPreparo, StatusPedido.Cancelado],
        [StatusPedido.EmPreparo] = [StatusPedido.NaFila, StatusPedido.Pronto, StatusPedido.Cancelado],
        [StatusPedido.Pronto] = [StatusPedido.EmPreparo, StatusPedido.Entregue, StatusPedido.Cancelado],
        [StatusPedido.Entregue] = [StatusPedido.Pronto], // Corrige uma entrega marcada por engano.
        [StatusPedido.Cancelado] = []
    };

    // Usado pelo Entity Framework ao ler do banco.
    private Pedido() { }

    public int Id { get; private set; }
    public string Identificacao { get; private set; } = "";
    public string? Observacao { get; private set; }
    public StatusPedido Status { get; private set; }
    public decimal ValorTotal { get; private set; }
    public DateTime CriadoEmUtc { get; private set; }
    public DateTime? EntregueEmUtc { get; private set; }

    /// <summary>Identifica a tentativa de criação, para que um reenvio não gere outro pedido.</summary>
    public Guid ChaveIdempotencia { get; private set; }

    /// <summary>Resumo do conteúdo enviado, para detectar a mesma chave com dados diferentes.</summary>
    public string HashConteudo { get; private set; } = "";

    public List<ItemPedido> Itens { get; } = [];
    public List<HistoricoStatus> Historico { get; } = [];

    public static Pedido Criar(
        string identificacao, string? observacao, IReadOnlyCollection<ItemPedido> itens,
        Guid chaveIdempotencia, string hashConteudo, DateTime agoraUtc)
    {
        if (string.IsNullOrWhiteSpace(identificacao))
            throw new RegraDeNegocioException("Informe a identificação do pedido.");
        if (itens.Count == 0)
            throw new RegraDeNegocioException("O pedido precisa ter pelo menos um item.");
        if (itens.Any(i => i.Quantidade is < 1 or > QuantidadeMaxima))
            throw new RegraDeNegocioException($"A quantidade deve estar entre 1 e {QuantidadeMaxima}.");

        var pedido = new Pedido
        {
            Identificacao = identificacao.Trim(),
            Observacao = string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim(),
            Status = StatusPedido.NaFila,
            ValorTotal = itens.Sum(i => i.Subtotal),
            CriadoEmUtc = agoraUtc,
            ChaveIdempotencia = chaveIdempotencia,
            HashConteudo = hashConteudo
        };
        pedido.Itens.AddRange(itens);
        pedido.Historico.Add(new HistoricoStatus
        {
            StatusNovo = StatusPedido.NaFila,
            AlteradoEmUtc = agoraUtc
        });
        return pedido;
    }

    public void AlterarStatus(StatusPedido novoStatus, DateTime agoraUtc)
    {
        if (!Transicoes[Status].Contains(novoStatus))
            throw new ConflitoException($"O pedido não pode mudar de {Status} para {novoStatus}.");

        Historico.Add(new HistoricoStatus
        {
            StatusAnterior = Status,
            StatusNovo = novoStatus,
            AlteradoEmUtc = agoraUtc
        });
        Status = novoStatus;
        EntregueEmUtc = novoStatus == StatusPedido.Entregue ? agoraUtc : null;
    }
}
