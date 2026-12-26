using System.Net;
using System.Net.Http.Json;
using DoForno.Api.DTOs;
using DoForno.Api.Models;

namespace DoForno.Tests;

/// <summary>O endpoint do painel e a entrega das páginas do frontend.</summary>
public class PainelTests(ApiFixture api) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    private readonly HttpClient _http = api.Autenticado;

    public Task InitializeAsync() => api.LimparAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Grava direto no banco um pedido que percorreu os status informados.</summary>
    private async Task<int> GravarAsync(DateTime quando, params StatusPedido[] caminho)
    {
        var pedido = Pedido.Criar("Mesa 8", null,
            [new ItemPedido { ProdutoId = 1, TamanhoId = 1, NomeProduto = "Calabresa", NomeTamanho = "Grande", Quantidade = 1, PrecoUnitario = 40m }],
            Guid.NewGuid(), "hash", quando);
        foreach (var status in caminho) pedido.AlterarStatus(status, quando);
        await api.NoBancoAsync(async db => { db.Pedidos.Add(pedido); await db.SaveChangesAsync(); });
        return pedido.Id;
    }

    [Fact]
    public async Task Traz_os_pedidos_em_andamento_e_so_os_entregues_hoje()
    {
        var hoje = RelogioDeTeste.Inicio.UtcDateTime;
        var ontem = hoje.AddDays(-1);
        const StatusPedido preparo = StatusPedido.EmPreparo, pronto = StatusPedido.Pronto, entregue = StatusPedido.Entregue;

        var esperados = new[]
        {
            await GravarAsync(ontem), // Em andamento desde ontem: continua no painel.
            await GravarAsync(hoje, preparo),
            await GravarAsync(hoje, preparo, pronto),
            await GravarAsync(hoje, preparo, pronto, entregue)
        };
        await GravarAsync(ontem, preparo, pronto, entregue);
        await GravarAsync(hoje, StatusPedido.Cancelado);

        var painel = (await _http.GetFromJsonAsync<PainelResponse>("/api/painel"))!;

        Assert.Equal(esperados, painel.Pedidos.Select(p => p.Id));
        Assert.Equal((1, 1, 1, 1, 40m),
            (painel.NaFila, painel.EmPreparo, painel.Prontos, painel.EntreguesHoje, painel.FaturamentoHoje));
    }

    [Theory]
    [InlineData("/", "text/html")]
    [InlineData("/login.html", "text/html")]
    [InlineData("/login.js", "text/javascript")]
    [InlineData("/app.js", "text/javascript")]
    [InlineData("/api.js", "text/javascript")]
    [InlineData("/style.css", "text/css")]
    public async Task Entrega_o_frontend(string caminho, string tipo)
    {
        var resposta = await _http.GetAsync(caminho);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(tipo, resposta.Content.Headers.ContentType!.MediaType);
        Assert.True(resposta.Headers.CacheControl is { NoCache: true } or { NoStore: true });
    }

    [Theory]
    [InlineData("/appsettings.json")]
    [InlineData("/../backend/DoForno.Api/appsettings.json")]
    [InlineData("/..%2fbackend/DoForno.Api/appsettings.json")]
    [InlineData("/README.md")]
    public async Task Nao_entrega_arquivos_fora_do_frontend(string caminho) =>
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync(caminho)).StatusCode);

    [Fact]
    public async Task Recusa_acesso_por_outro_endereco()
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/painel");
        requisicao.Headers.Host = "pizzaria.exemplo.com";
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.SendAsync(requisicao)).StatusCode);
    }
}
