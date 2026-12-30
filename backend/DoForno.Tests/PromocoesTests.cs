using System.Net;
using System.Net.Http.Json;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using DoForno.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Tests;

/// <summary>O cálculo de preços, sem banco nem HTTP.</summary>
public class CalculadoraDePrecosTests
{
    [Theory]
    [InlineData(TipoDesconto.Percentual, 10, 40, 36d)]
    [InlineData(TipoDesconto.Percentual, 33.33, 45, 30d)]     // 30,0015
    [InlineData(TipoDesconto.Percentual, 12.5, 45.9, 40.16)] // 40,1625
    [InlineData(TipoDesconto.Percentual, 50, 0.05, 0.03)]    // 0,025: meio centavo arredonda para cima.
    [InlineData(TipoDesconto.ValorFixo, 5, 48, 43d)]
    [InlineData(TipoDesconto.ValorFixo, 39.99, 40, 0.01)]
    [InlineData(TipoDesconto.ValorFixo, 40, 40, null)]       // Zeraria.
    [InlineData(TipoDesconto.ValorFixo, 60, 40, null)]       // Ficaria negativo.
    [InlineData(TipoDesconto.Percentual, 100, 40, null)]
    [InlineData(TipoDesconto.Percentual, 0.01, 40, null)]    // Não muda nem um centavo.
    public void Aplica_o_desconto_e_nunca_zera(TipoDesconto tipo, double desconto, double preco, double? esperado) =>
        Assert.Equal((decimal?)esperado, CalculadoraDePrecos.Aplicar(tipo, (decimal)desconto, (decimal)preco));

    [Fact]
    public void Usa_o_maior_desconto_e_ignora_o_invalido()
    {
        Promocao Nova(string nome, TipoDesconto tipo, decimal desconto, int produtoId = 1) => new()
        {
            Nome = nome, TipoDesconto = tipo, Desconto = desconto,
            Produtos = { new Produto { Id = produtoId, Nome = "X" } }
        };
        Promocao[] ativas =
        [
            Nova("10%", TipoDesconto.Percentual, 10), Nova("R$ 6", TipoDesconto.ValorFixo, 6),
            Nova("Erro", TipoDesconto.ValorFixo, 90), Nova("Outra pizza", TipoDesconto.ValorFixo, 30, produtoId: 2)
        ];
        Assert.Equal(new PrecoCalculado(34m, 40m, "R$ 6"), CalculadoraDePrecos.Calcular(1, 40m, ativas));
        Assert.Equal(new PrecoCalculado(90m, 100m, "10%"), CalculadoraDePrecos.Calcular(1, 100m, ativas[..2]));
        Assert.Equal(new PrecoCalculado(50m, null, null), CalculadoraDePrecos.Calcular(3, 50m, ativas));
    }
}

/// <summary>Cadastro pelo painel e o efeito no cardápio, no Xau e nos pedidos.</summary>
public class PromocoesTests(ApiFixture api) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    private readonly HttpClient _equipe = api.Autenticado;
    private readonly HttpClient _cliente = api.CriarNavegador();

    public Task InitializeAsync() => api.LimparAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    // O relógio de teste marca 26/12/2026, 12:00 em Brasília.
    private static Dictionary<string, object?> Corpo(params (string Campo, object? Valor)[] trocas)
    {
        var corpo = new Dictionary<string, object?>
        {
            ["nome"] = "Semana da Calabresa", ["tipoDesconto"] = "Percentual", ["desconto"] = 25m,
            ["inicio"] = "2026-12-26T10:00", ["fim"] = "2026-12-27T00:00", ["ativa"] = true, ["produtoIds"] = new[] { 1 }
        };
        foreach (var (campo, valor) in trocas) corpo[campo] = valor;
        return corpo;
    }

    private async Task<PromocaoResponse> CriarAsync(params (string, object?)[] trocas)
    {
        var resposta = await _equipe.PostAsJsonAsync("/api/promocoes", Corpo(trocas));
        Assert.True(resposta.StatusCode == HttpStatusCode.Created, await resposta.Content.ReadAsStringAsync());
        return (await resposta.Content.ReadFromJsonAsync<PromocaoResponse>())!;
    }

    private async Task<PrecoResponse> NoCardapioAsync(int produtoId = 1) =>
        (await _cliente.GetFromJsonAsync<List<ProdutoResponse>>("/api/produtos"))!.Single(p => p.Id == produtoId).Precos.Single();

    private async Task<PizzaSugerida> NoXauAsync(string mensagem = "quanto custa a calabresa?") =>
        (await PerguntarAsync(mensagem)).Pizzas.First();

    private async Task<RespostaAssistente> PerguntarAsync(string mensagem) =>
        (await (await _cliente.PostAsJsonAsync("/api/assistente/mensagem", new { mensagem }))
            .Content.ReadFromJsonAsync<RespostaAssistente>())!;

    private async Task<PedidoResponse> PedirAsync(int produtoId = 1, int quantidade = 1, Guid? chave = null)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/pedidos")
        {
            Content = JsonContent.Create(new { identificacao = "Mesa 1", itens = new[] { new { produtoId, tamanhoId = 1, quantidade } } })
        };
        requisicao.Headers.Add("Idempotency-Key", (chave ?? Guid.NewGuid()).ToString());
        var resposta = await _equipe.SendAsync(requisicao);
        Assert.True(resposta.IsSuccessStatusCode);
        return (await resposta.Content.ReadFromJsonAsync<PedidoResponse>())!;
    }

    private async Task AssertPrecoEmTodaParteAsync(decimal valor, decimal? original)
    {
        var cardapio = await NoCardapioAsync();
        var xau = await NoXauAsync();
        Assert.Equal((valor, original), (cardapio.Valor, cardapio.ValorOriginal));
        Assert.Equal((valor, original, cardapio.Promocao), (xau.Preco, xau.PrecoOriginal, xau.Promocao));
        var pedido = await PedirAsync(quantidade: 3);
        Assert.Equal((valor, valor * 3), (pedido.Itens.Single().PrecoUnitario, pedido.ValorTotal));
    }

    /* Mesmo preço em toda parte */

    [Theory]
    [InlineData("Percentual", 25, 30)]
    [InlineData("Percentual", 12.34, 35.06)]
    [InlineData("ValorFixo", 7.5, 32.5)]
    public async Task Cardapio_Xau_e_pedido_usam_o_mesmo_preco(string tipo, double desconto, double esperado)
    {
        await AssertPrecoEmTodaParteAsync(40m, null);
        await CriarAsync(("tipoDesconto", tipo), ("desconto", desconto));
        await AssertPrecoEmTodaParteAsync((decimal)esperado, 40m);
        Assert.Equal((45m, null), ((await NoCardapioAsync(2)).Valor, (await NoCardapioAsync(2)).ValorOriginal));
    }

    [Fact]
    public async Task Periodo_segue_o_horario_de_Brasilia()
    {
        await CriarAsync(("inicio", "2026-12-26T18:00"), ("fim", "2026-12-26T22:00"));
        foreach (var (horaUtc, valor) in new[] { (20, 40m), (21, 30m), (24, 30m), (25, 40m) }) // 17h, 18h, 21h e 22h.
        {
            api.Relogio.Agora = new DateTimeOffset(2026, 12, 26, 0, 0, 0, TimeSpan.Zero).AddHours(horaUtc);
            await AssertPrecoEmTodaParteAsync(valor, valor == 40m ? null : 40m);
        }
    }

    [Fact]
    public async Task Desativar_e_ativar_vale_na_hora()
    {
        var promocao = await CriarAsync();
        foreach (var (ativa, valor, situacao) in new[] { (false, 40m, SituacaoPromocao.Desativada), (true, 30m, SituacaoPromocao.Vigente) })
        {
            var resposta = await _equipe.PatchAsJsonAsync($"/api/promocoes/{promocao.Id}/ativa", new { ativa });
            Assert.Equal(situacao, (await resposta.Content.ReadFromJsonAsync<PromocaoResponse>())!.Situacao);
            await AssertPrecoEmTodaParteAsync(valor, ativa ? 40m : null);
        }
    }

    [Fact]
    public async Task Pedidos_antigos_nao_mudam_com_a_promocao()
    {
        var chave = Guid.NewGuid();
        var antes = await PedirAsync();
        var promocao = await CriarAsync();
        var durante = await PedirAsync(chave: chave);

        await _equipe.PutAsJsonAsync($"/api/promocoes/{promocao.Id}", Corpo(("desconto", 50m)));
        Assert.Equal(20m, (await PedirAsync()).ValorTotal);
        await _equipe.PatchAsJsonAsync($"/api/promocoes/{promocao.Id}/ativa", new { ativa = false });

        Assert.Equal(40m, (await _equipe.GetFromJsonAsync<PedidoResponse>($"/api/pedidos/{antes.Id}"))!.ValorTotal);
        Assert.Equal(30m, (await _equipe.GetFromJsonAsync<PedidoResponse>($"/api/pedidos/{durante.Id}"))!.ValorTotal);
        // Reenvio depois do fim da promoção: devolve o pedido já feito, com o preço da época.
        var reenvio = await PedirAsync(chave: chave);
        Assert.Equal((durante.Id, 30m), (reenvio.Id, reenvio.ValorTotal));
    }

    [Fact]
    public async Task Xau_considera_o_preco_promocional_no_orcamento()
    {
        Assert.DoesNotContain((await PerguntarAsync("quero queijo por até 40 reais")).Pizzas, p => p.Id == 3);
        await CriarAsync(("tipoDesconto", "ValorFixo"), ("desconto", 15m), ("produtoIds", new[] { 3 }));

        Assert.Equal((3, 35m, 50m), await Resumo("quero queijo por até 40 reais"));
        Assert.Equal((3, 35m, 50m), await Resumo("Qual é a pizza mais barata?"));
        Assert.Equal((3, 35m, 50m), await Resumo("Tem promoção?"));

        async Task<(int, decimal, decimal?)> Resumo(string mensagem)
        {
            var pizza = Assert.Single((await PerguntarAsync(mensagem)).Pizzas);
            return (pizza.Id, pizza.Preco, pizza.PrecoOriginal);
        }
    }

    /* Cadastro */

    [Fact]
    public async Task Cadastra_edita_e_lista()
    {
        var criada = await CriarAsync(("descricao", "  Só no balcão "), ("produtoIds", new[] { 1, 2 }));
        Assert.Equal((SituacaoPromocao.Vigente, "Só no balcão"), (criada.Situacao, criada.Descricao));
        Assert.Equal(new DateTime(2026, 12, 26, 10, 0, 0), criada.Inicio);
        Assert.Equal([30m, 33.75m], criada.Produtos.Select(p => p.Precos.Single().Valor));

        var resposta = await _equipe.PutAsJsonAsync($"/api/promocoes/{criada.Id}", Corpo(
            ("nome", "Nova"), ("tipoDesconto", "ValorFixo"), ("desconto", 5m), ("produtoIds", new[] { 2, 4 }),
            ("inicio", "2026-12-28T10:00"), ("fim", "2026-12-30T10:00")));
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var salva = Assert.Single((await _equipe.GetFromJsonAsync<List<PromocaoResponse>>("/api/promocoes"))!);
        Assert.Equal((criada.Id, "Nova", 5m, SituacaoPromocao.Agendada), (salva.Id, salva.Nome, salva.Desconto, salva.Situacao));
        Assert.Equal([4, 2], salva.Produtos.Select(p => p.Id)); // Por nome: Frango, Marguerita.
        Assert.Equal(40m, (await NoCardapioAsync()).Valor);
    }

    [Theory]
    [InlineData("nome", "   ")]
    [InlineData("nome", null)]
    [InlineData("tipoDesconto", "Gratis")]
    [InlineData("tipoDesconto", 7)]
    [InlineData("desconto", 0)]
    [InlineData("desconto", -10)]
    [InlineData("desconto", 100)]
    [InlineData("desconto", 150)]
    [InlineData("desconto", 10.555)]
    [InlineData("desconto", null)]
    [InlineData("fim", "2026-12-26T10:00")]      // Igual ao início.
    [InlineData("fim", "2026-12-25T10:00")]
    [InlineData("fim", null)]
    [InlineData("inicio", "2026-12-26T10:00Z")]  // Com fuso.
    [InlineData("inicio", "0001-01-01T00:00")]
    [InlineData("ativa", null)]
    [InlineData("produtoIds", new int[0])]
    [InlineData("produtoIds", null)]
    [InlineData("produtoIds", new[] { 1, 1 })]
    public async Task Dados_invalidos_recebem_400(string campo, object? valor)
    {
        var resposta = await _equipe.PostAsJsonAsync("/api/promocoes", Corpo((campo, valor)));
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Empty((await _equipe.GetFromJsonAsync<List<PromocaoResponse>>("/api/promocoes"))!);
    }

    [Theory]
    [InlineData("ValorFixo", 40, 1, "não serve para Calabresa (Grande)")]
    [InlineData("ValorFixo", 45, 3, "não serve para Calabresa (Grande)")] // Serve para a de R$ 50, não para a de R$ 40.
    [InlineData("Percentual", 0.01, 1, "não serve para Calabresa (Grande)")]
    [InlineData("Percentual", 10, 999, "não existe mais")]
    public async Task Desconto_impossivel_recebe_422(string tipo, double desconto, int outroProduto, string trecho)
    {
        int[] produtoIds = outroProduto == 1 ? [1] : [1, outroProduto];
        var resposta = await _equipe.PostAsJsonAsync("/api/promocoes",
            Corpo(("tipoDesconto", tipo), ("desconto", desconto), ("produtoIds", produtoIds)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        var problema = await resposta.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.Contains(trecho, problema!.Title);
    }

    [Fact]
    public async Task Edicao_invalida_nao_altera_nada()
    {
        var promocao = await CriarAsync();
        var resposta = await _equipe.PutAsJsonAsync($"/api/promocoes/{promocao.Id}",
            Corpo(("nome", "Errada"), ("tipoDesconto", "ValorFixo"), ("desconto", 99m)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        Assert.Equal("Semana da Calabresa", (await _equipe.GetFromJsonAsync<PromocaoResponse>($"/api/promocoes/{promocao.Id}"))!.Nome);
    }

    [Fact]
    public async Task Promocao_encerrada_nao_pode_ser_criada_nem_ativada()
    {
        var passada = await _equipe.PostAsJsonAsync("/api/promocoes", Corpo(("fim", "2026-12-26T11:00")));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, passada.StatusCode);

        var promocao = await CriarAsync(("ativa", false), ("fim", "2026-12-26T13:00"));
        api.Relogio.Agora = RelogioDeTeste.Inicio.AddHours(2);
        var ativar = await _equipe.PatchAsJsonAsync($"/api/promocoes/{promocao.Id}/ativa", new { ativa = true });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, ativar.StatusCode);
    }

    [Fact]
    public async Task Preco_reduzido_depois_do_cadastro_nunca_fica_negativo()
    {
        var promocao = await CriarAsync(("tipoDesconto", "ValorFixo"), ("desconto", 30m));
        await api.NoBancoAsync(db => db.ProdutoPrecos.Where(p => p.ProdutoId == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Valor, 25m)));
        await AssertPrecoEmTodaParteAsync(25m, null);

        await _equipe.PatchAsJsonAsync($"/api/promocoes/{promocao.Id}/ativa", new { ativa = false });
        var ativar = await _equipe.PatchAsJsonAsync($"/api/promocoes/{promocao.Id}/ativa", new { ativa = true });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, ativar.StatusCode);
    }

    /* Proteção */

    [Fact]
    public async Task Sem_login_ou_sem_token_nada_e_feito()
    {
        var promocao = await CriarAsync();
        var visitante = api.CriarNavegador();
        await ApiFixture.RenovarTokenAsync(visitante);
        var url = $"/api/promocoes/{promocao.Id}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitante.GetAsync("/api/promocoes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitante.PostAsJsonAsync("/api/promocoes", Corpo())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitante.PutAsJsonAsync(url, Corpo())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitante.PatchAsJsonAsync(url + "/ativa", new { ativa = false })).StatusCode);

        var semToken = await api.CriarNavegadorAutenticadoAsync();
        semToken.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await semToken.PostAsJsonAsync("/api/promocoes", Corpo())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await semToken.PatchAsJsonAsync(url + "/ativa", new { ativa = false })).StatusCode);
        Assert.Equal(30m, (await NoCardapioAsync()).Valor);
    }

    [Theory]
    [InlineData("/promocoes.html")]
    [InlineData("/promocoes.js")]
    [InlineData("/comum.js")]
    public async Task Pagina_de_promocoes_exige_login(string caminho)
    {
        Assert.Equal(HttpStatusCode.Redirect, (await _cliente.GetAsync(caminho)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _equipe.GetAsync(caminho)).StatusCode);
    }

    [Fact]
    public async Task Promocao_inexistente_recebe_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _equipe.GetAsync("/api/promocoes/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _equipe.PutAsJsonAsync("/api/promocoes/999", Corpo())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _equipe.PatchAsJsonAsync("/api/promocoes/999/ativa", new { ativa = true })).StatusCode);
    }
}
