using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Tests;

/// <summary>A API completa: HTTP, validação, serviço e banco.</summary>
public class PedidosApiTests(ApiFixture api) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    private readonly HttpClient _http = api.CreateClient();

    public Task InitializeAsync() => api.LimparAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static object Corpo(int quantidade = 1, int produtoId = 1, string nome = "Mesa 8") => new
    {
        identificacao = nome,
        itens = new[] { new { produtoId, tamanhoId = 1, quantidade } }
    };

    private Task<HttpResponseMessage> EnviarAsync(object corpo, string? chave)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/pedidos") { Content = JsonContent.Create(corpo) };
        if (chave is not null) requisicao.Headers.Add("Idempotency-Key", chave);
        return _http.SendAsync(requisicao);
    }

    private async Task<PedidoResponse> CriarAsync(object? corpo = null)
    {
        var resposta = await EnviarAsync(corpo ?? Corpo(), Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<PedidoResponse>())!;
    }

    private Task<HttpResponseMessage> MudarAsync(int id, string atual, string novo) =>
        _http.PatchAsJsonAsync($"/api/pedidos/{id}/status", new { statusAtual = atual, novoStatus = novo });

    private Task<HttpResponseMessage> CancelarAsync(int id, string atual) =>
        _http.PostAsJsonAsync($"/api/pedidos/{id}/cancelamento", new { statusAtual = atual });

    private async Task EntregarAsync(int id)
    {
        Assert.Equal(HttpStatusCode.OK, (await MudarAsync(id, "NaFila", "EmPreparo")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await MudarAsync(id, "EmPreparo", "Pronto")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await MudarAsync(id, "Pronto", "Entregue")).StatusCode);
    }

    private async Task<PedidoResponse> ObterAsync(int id) =>
        (await _http.GetFromJsonAsync<PedidoResponse>($"/api/pedidos/{id}"))!;

    private async Task<int> TotalAsync() =>
        (await _http.GetFromJsonAsync<PaginaPedidosResponse>("/api/pedidos"))!.Total;

    [Fact]
    public async Task Cria_com_valores_calculados_pela_api()
    {
        var resposta = await EnviarAsync(new
        {
            identificacao = "  Mesa 8 ",
            observacao = "Sem cebola",
            valorTotal = 1, // Deve ser ignorado.
            itens = new object[]
            {
                new { produtoId = 1, tamanhoId = 1, quantidade = 2, precoUnitario = 0.01 },
                new { produtoId = 3, tamanhoId = 1, quantidade = 1 }
            }
        }, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var criado = (await resposta.Content.ReadFromJsonAsync<PedidoResponse>())!;
        Assert.EndsWith($"/api/pedidos/{criado.Id}", resposta.Headers.Location!.ToString());

        var salvo = await ObterAsync(criado.Id);
        Assert.Equal("Mesa 8", salvo.Identificacao);
        Assert.Equal(130m, salvo.ValorTotal);
        Assert.Equal([40m, 50m], salvo.Itens.Select(i => i.PrecoUnitario));
        Assert.Equal(DateTimeKind.Utc, salvo.CriadoEmUtc.Kind);
        Assert.Equal(RelogioDeTeste.Inicio.UtcDateTime, salvo.CriadoEmUtc);
    }

    [Fact]
    public async Task Mudar_o_cardapio_nao_altera_pedido_antigo()
    {
        var antigo = await CriarAsync();
        await api.NoBancoAsync(db => db.ProdutoPrecos.Where(p => p.ProdutoId == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Valor, 99m)));

        Assert.Equal(40m, (await ObterAsync(antigo.Id)).ValorTotal);
        Assert.Equal(99m, (await CriarAsync()).ValorTotal);
    }

    [Theory]
    [InlineData("""{"identificacao":"Mesa 1","itens":[]}""")]
    [InlineData("""{"identificacao":"Mesa 1","itens":null}""")]
    [InlineData("""{"identificacao":"Mesa 1"}""")]
    [InlineData("""{"identificacao":"Mesa 1","itens":[null]}""")]
    [InlineData("""{"identificacao":"   ","itens":[{"produtoId":1,"tamanhoId":1,"quantidade":1}]}""")]
    [InlineData("""{"identificacao":"123456789012345678901234567890123456","itens":[{"produtoId":1,"tamanhoId":1,"quantidade":1}]}""")]
    [InlineData("""{"identificacao":"Mesa 1","itens":[{"produtoId":1,"tamanhoId":1}]}""")]
    [InlineData("""{"identificacao":"Mesa 1","itens":[{"produtoId":1,"tamanhoId":1,"quantidade":0}]}""")]
    [InlineData("""{"identificacao":"Mesa 1","itens":[{"produtoId":1,"tamanhoId":1,"quantidade":21}]}""")]
    [InlineData("""{"identificacao":"Mesa 1","itens":[{"produtoId":1,"tamanhoId":1,"quantidade":1.5}]}""")]
    [InlineData("""{"identificacao":"Mesa 1","itens":[{"produtoId":1,"tamanhoId":1,"quantidade":1},{"produtoId":1,"tamanhoId":1,"quantidade":2}]}""")]
    [InlineData("isto não é json")]
    public async Task Dados_invalidos_recebem_400_e_nada_e_gravado(string json)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/pedidos")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        requisicao.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.BadRequest, (await _http.SendAsync(requisicao)).StatusCode);
        Assert.Equal(0, await TotalAsync());
    }

    [Fact]
    public async Task Produto_inexistente_ou_inativo_recebe_422()
    {
        await api.NoBancoAsync(db => db.Produtos.Where(p => p.Id == 2)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Ativo, false)));

        foreach (var produtoId in new[] { 2, 999 })
        {
            var resposta = await EnviarAsync(Corpo(produtoId: produtoId), Guid.NewGuid().ToString());
            Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        }
        Assert.Equal(0, await TotalAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    public async Task Chave_ausente_ou_invalida_recebe_400(string? chave) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await EnviarAsync(Corpo(), chave)).StatusCode);

    [Fact]
    public async Task Reenvio_com_a_mesma_chave_devolve_o_mesmo_pedido()
    {
        var chave = Guid.NewGuid().ToString();
        var primeira = await EnviarAsync(Corpo(), chave);
        var segunda = await EnviarAsync(Corpo(), chave);

        Assert.Equal(HttpStatusCode.Created, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        Assert.Equal((await primeira.Content.ReadFromJsonAsync<PedidoResponse>())!.Id,
            (await segunda.Content.ReadFromJsonAsync<PedidoResponse>())!.Id);
        Assert.Equal(1, await TotalAsync());
    }

    [Fact]
    public async Task Mesma_chave_com_outro_conteudo_recebe_422()
    {
        var chave = Guid.NewGuid().ToString();
        await EnviarAsync(Corpo(quantidade: 1), chave);

        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await EnviarAsync(Corpo(quantidade: 2), chave)).StatusCode);
        Assert.Equal(1, await TotalAsync());
    }

    [Fact]
    public async Task Envios_simultaneos_com_a_mesma_chave_criam_um_pedido()
    {
        var chave = Guid.NewGuid().ToString();
        var respostas = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => EnviarAsync(Corpo(), chave)));

        Assert.All(respostas, r => Assert.True(r.IsSuccessStatusCode, r.StatusCode.ToString()));
        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(1, await TotalAsync());
    }

    [Fact]
    public async Task Percorre_as_etapas_e_registra_o_historico()
    {
        var pedido = await CriarAsync();
        await EntregarAsync(pedido.Id);

        var salvo = await ObterAsync(pedido.Id);
        Assert.Equal(StatusPedido.Entregue, salvo.Status);
        Assert.NotNull(salvo.EntregueEmUtc);
        Assert.Equal(DateTimeKind.Utc, salvo.EntregueEmUtc.Value.Kind);
        Assert.Equal([StatusPedido.NaFila, StatusPedido.EmPreparo, StatusPedido.Pronto, StatusPedido.Entregue],
            salvo.Historico.Select(h => h.StatusNovo));
    }

    [Fact]
    public async Task Pular_etapa_ou_usar_tela_desatualizada_recebe_409()
    {
        var pedido = await CriarAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await MudarAsync(pedido.Id, "NaFila", "Entregue")).StatusCode);

        await EntregarAsync(pedido.Id);
        // A tela ainda mostra "na fila". Sem o statusAtual, isto desfaria a entrega.
        Assert.Equal(HttpStatusCode.Conflict, (await MudarAsync(pedido.Id, "NaFila", "EmPreparo")).StatusCode);
        Assert.Equal(StatusPedido.Entregue, (await ObterAsync(pedido.Id)).Status);
    }

    [Fact]
    public async Task Mudancas_simultaneas_sao_registradas_uma_unica_vez()
    {
        // Várias rodadas, porque o deadlock do MySQL não acontece em todas.
        for (var rodada = 0; rodada < 5; rodada++)
        {
            var pedido = await CriarAsync();
            var respostas = await Task.WhenAll(
                Enumerable.Range(0, 8).Select(_ => MudarAsync(pedido.Id, "NaFila", "EmPreparo")));

            Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Equal(7, respostas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
            Assert.Equal(2, (await ObterAsync(pedido.Id)).Historico.Count);
        }
    }

    [Fact]
    public async Task Banco_recusa_gravar_sobre_um_status_ja_alterado()
    {
        var id = (await CriarAsync()).Id;
        await api.NoBancoAsync(async primeiro => await api.NoBancoAsync(async segundo =>
        {
            // Os dois leem "na fila" antes de qualquer um gravar.
            var a = await primeiro.Pedidos.SingleAsync(p => p.Id == id);
            var b = await segundo.Pedidos.SingleAsync(p => p.Id == id);

            a.AlterarStatus(StatusPedido.Cancelado, DateTime.UtcNow);
            await primeiro.SaveChangesAsync();

            b.AlterarStatus(StatusPedido.EmPreparo, DateTime.UtcNow);
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => segundo.SaveChangesAsync());
        }));

        var salvo = await ObterAsync(id);
        Assert.Equal(StatusPedido.Cancelado, salvo.Status);
        Assert.Equal(2, salvo.Historico.Count);
    }

    [Theory]
    [InlineData("""{"statusAtual":"NaFila"}""")]
    [InlineData("""{"novoStatus":"EmPreparo"}""")]
    [InlineData("""{"statusAtual":"NaFila","novoStatus":"Assado"}""")]
    [InlineData("""{"statusAtual":"NaFila","novoStatus":99}""")]
    [InlineData("""{"statusAtual":"NaFila","novoStatus":"Cancelado"}""")]
    public async Task Status_invalido_recebe_400(string json)
    {
        var pedido = await CriarAsync();
        var resposta = await _http.PatchAsync($"/api/pedidos/{pedido.Id}/status",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Cancela_na_fila_mas_nao_depois_da_entrega_nem_duas_vezes()
    {
        var cancelado = await CriarAsync();
        Assert.Equal(HttpStatusCode.OK, (await CancelarAsync(cancelado.Id, "NaFila")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await CancelarAsync(cancelado.Id, "Cancelado")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await MudarAsync(cancelado.Id, "Cancelado", "NaFila")).StatusCode);

        var entregue = await CriarAsync();
        await EntregarAsync(entregue.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await CancelarAsync(entregue.Id, "Entregue")).StatusCode);
    }

    [Fact]
    public async Task Pedido_inexistente_recebe_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/pedidos/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await MudarAsync(999999, "NaFila", "EmPreparo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CancelarAsync(999999, "NaFila")).StatusCode);
    }

    [Fact]
    public async Task Lista_com_filtro_e_paginas()
    {
        var a = await CriarAsync();
        var b = await CriarAsync();
        var c = await CriarAsync();
        await MudarAsync(b.Id, "NaFila", "EmPreparo");

        var pagina2 = (await _http.GetFromJsonAsync<PaginaPedidosResponse>("/api/pedidos?pagina=2&tamanhoPagina=2"))!;
        Assert.Equal(3, pagina2.Total);
        Assert.Equal(a.Id, Assert.Single(pagina2.Pedidos).Id);

        var naFila = (await _http.GetFromJsonAsync<PaginaPedidosResponse>("/api/pedidos?status=NaFila"))!;
        Assert.Equal([c.Id, a.Id], naFila.Pedidos.Select(p => p.Id));
        Assert.All(naFila.Pedidos, p => Assert.Single(p.Itens));
    }

    [Theory]
    [InlineData("pagina=0")]
    [InlineData("tamanhoPagina=101")]
    [InlineData("status=Assado")]
    [InlineData("status=99")]
    public async Task Listagem_com_parametro_invalido_recebe_400(string parametros) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/pedidos?" + parametros)).StatusCode);

    [Fact]
    public async Task Indicadores_sem_pedidos_sao_zero() =>
        Assert.Equal(new IndicadoresResponse(0, 0, 0, 0, 0, 0, 0),
            await _http.GetFromJsonAsync<IndicadoresResponse>("/api/indicadores"));

    [Fact]
    public async Task Indicadores_somam_so_entregues_e_seguem_o_dia_de_Brasilia()
    {
        // 23h59 de 25/12 em Brasília, que já é dia 26 em UTC: não conta como hoje.
        api.Relogio.Agora = new DateTimeOffset(2026, 12, 26, 2, 59, 0, TimeSpan.Zero);
        await EntregarAsync((await CriarAsync(Corpo(quantidade: 1))).Id);

        // 00h00 de 26/12 em Brasília: conta.
        api.Relogio.Agora = new DateTimeOffset(2026, 12, 26, 3, 0, 0, TimeSpan.Zero);
        await EntregarAsync((await CriarAsync(Corpo(quantidade: 2))).Id);

        api.Relogio.Agora = RelogioDeTeste.Inicio;
        await CriarAsync();
        await MudarAsync((await CriarAsync()).Id, "NaFila", "EmPreparo");
        var pronto = await CriarAsync();
        await MudarAsync(pronto.Id, "NaFila", "EmPreparo");
        await MudarAsync(pronto.Id, "EmPreparo", "Pronto");
        await CancelarAsync((await CriarAsync()).Id, "NaFila");

        Assert.Equal(new IndicadoresResponse(1, 1, 1, 2, 120m, 1, 80m),
            await _http.GetFromJsonAsync<IndicadoresResponse>("/api/indicadores"));
    }

    [Fact]
    public async Task Entrega_desfeita_sai_do_faturamento()
    {
        var pedido = await CriarAsync();
        await EntregarAsync(pedido.Id);
        await MudarAsync(pedido.Id, "Entregue", "Pronto");

        Assert.Equal(new IndicadoresResponse(0, 0, 1, 0, 0, 0, 0),
            await _http.GetFromJsonAsync<IndicadoresResponse>("/api/indicadores"));
    }

    [Fact]
    public async Task Datas_saem_no_json_em_utc()
    {
        var pedido = await CriarAsync();
        using var json = JsonDocument.Parse(await _http.GetStringAsync($"/api/pedidos/{pedido.Id}"));
        Assert.EndsWith("Z", json.RootElement.GetProperty("criadoEmUtc").GetString());
        Assert.Equal("NaFila", json.RootElement.GetProperty("status").GetString());
    }
}
