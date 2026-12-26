using DoForno.Api.Errors;
using DoForno.Api.Models;

namespace DoForno.Tests;

/// <summary>Regras do pedido, sem banco nem HTTP.</summary>
public class PedidoTests
{
    private static readonly DateTime Agora = new(2026, 12, 26, 15, 0, 0, DateTimeKind.Utc);

    private static ItemPedido Item(int quantidade = 1, decimal preco = 40m) => new()
    {
        ProdutoId = 1, TamanhoId = 1, NomeProduto = "Calabresa", NomeTamanho = "Grande",
        Quantidade = quantidade, PrecoUnitario = preco
    };

    private static Pedido Criar(params ItemPedido[] itens) =>
        Pedido.Criar("Mesa 8", null, itens, Guid.NewGuid(), "hash", Agora);

    private static Pedido CriarEm(StatusPedido status)
    {
        var pedido = Criar(Item());
        if (status is StatusPedido.EmPreparo or StatusPedido.Pronto or StatusPedido.Entregue)
            pedido.AlterarStatus(StatusPedido.EmPreparo, Agora);
        if (status is StatusPedido.Pronto or StatusPedido.Entregue)
            pedido.AlterarStatus(StatusPedido.Pronto, Agora);
        if (status is StatusPedido.Entregue or StatusPedido.Cancelado)
            pedido.AlterarStatus(status, Agora);
        return pedido;
    }

    [Fact]
    public void Novo_pedido_entra_na_fila_com_total_calculado_e_historico()
    {
        var pedido = Criar(Item(2, 40m), Item(3, 45.50m));

        Assert.Equal(StatusPedido.NaFila, pedido.Status);
        Assert.Equal(216.50m, pedido.ValorTotal);
        var registro = Assert.Single(pedido.Historico);
        Assert.Null(registro.StatusAnterior);
        Assert.Equal(StatusPedido.NaFila, registro.StatusNovo);
    }

    [Fact]
    public void Pedido_sem_itens_e_recusado() =>
        Assert.Throws<RegraDeNegocioException>(() => Criar());

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(21)]
    public void Quantidade_fora_do_limite_e_recusada(int quantidade) =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(Item(quantidade)));

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public void Quantidade_nos_limites_e_aceita(int quantidade) =>
        Assert.Equal(quantidade * 40m, Criar(Item(quantidade)).ValorTotal);

    // Todas as 25 combinações, para que nenhuma transição mude sem um teste falhar.
    [Theory]
    [InlineData(StatusPedido.NaFila, StatusPedido.NaFila, false)]
    [InlineData(StatusPedido.NaFila, StatusPedido.EmPreparo, true)]
    [InlineData(StatusPedido.NaFila, StatusPedido.Pronto, false)]
    [InlineData(StatusPedido.NaFila, StatusPedido.Entregue, false)]
    [InlineData(StatusPedido.NaFila, StatusPedido.Cancelado, true)]
    [InlineData(StatusPedido.EmPreparo, StatusPedido.NaFila, true)]
    [InlineData(StatusPedido.EmPreparo, StatusPedido.EmPreparo, false)]
    [InlineData(StatusPedido.EmPreparo, StatusPedido.Pronto, true)]
    [InlineData(StatusPedido.EmPreparo, StatusPedido.Entregue, false)]
    [InlineData(StatusPedido.EmPreparo, StatusPedido.Cancelado, true)]
    [InlineData(StatusPedido.Pronto, StatusPedido.NaFila, false)]
    [InlineData(StatusPedido.Pronto, StatusPedido.EmPreparo, true)]
    [InlineData(StatusPedido.Pronto, StatusPedido.Pronto, false)]
    [InlineData(StatusPedido.Pronto, StatusPedido.Entregue, true)]
    [InlineData(StatusPedido.Pronto, StatusPedido.Cancelado, true)]
    [InlineData(StatusPedido.Entregue, StatusPedido.NaFila, false)]
    [InlineData(StatusPedido.Entregue, StatusPedido.EmPreparo, false)]
    [InlineData(StatusPedido.Entregue, StatusPedido.Pronto, true)]
    [InlineData(StatusPedido.Entregue, StatusPedido.Entregue, false)]
    [InlineData(StatusPedido.Entregue, StatusPedido.Cancelado, false)]
    [InlineData(StatusPedido.Cancelado, StatusPedido.NaFila, false)]
    [InlineData(StatusPedido.Cancelado, StatusPedido.EmPreparo, false)]
    [InlineData(StatusPedido.Cancelado, StatusPedido.Pronto, false)]
    [InlineData(StatusPedido.Cancelado, StatusPedido.Entregue, false)]
    [InlineData(StatusPedido.Cancelado, StatusPedido.Cancelado, false)]
    public void Transicoes_de_status(StatusPedido de, StatusPedido para, bool permitida)
    {
        var pedido = CriarEm(de);
        var registros = pedido.Historico.Count;

        if (permitida)
        {
            pedido.AlterarStatus(para, Agora);
            Assert.Equal(para, pedido.Status);
            Assert.Equal(registros + 1, pedido.Historico.Count);
            Assert.Equal(de, pedido.Historico[^1].StatusAnterior);
        }
        else
        {
            Assert.Throws<ConflitoException>(() => pedido.AlterarStatus(para, Agora));
            Assert.Equal(de, pedido.Status);
            Assert.Equal(registros, pedido.Historico.Count);
        }
    }

    [Fact]
    public void Data_de_entrega_e_gravada_e_apagada_ao_voltar()
    {
        var pedido = CriarEm(StatusPedido.Entregue);
        Assert.Equal(Agora, pedido.EntregueEmUtc);

        pedido.AlterarStatus(StatusPedido.Pronto, Agora);
        Assert.Null(pedido.EntregueEmUtc);
    }
}
