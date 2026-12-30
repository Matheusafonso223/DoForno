using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Tests;

/// <summary>A área pública do cliente. Todas as chamadas são feitas sem sessão.</summary>
public class CardapioTests(ApiFixture api) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    private readonly HttpClient _http = api.CriarNavegador();

    public Task InitializeAsync() => api.LimparAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<List<ProdutoResponse>> ListarAsync(string parametros = "") =>
        (await _http.GetFromJsonAsync<List<ProdutoResponse>>("/api/produtos" + parametros))!;

    [Theory]
    [InlineData("/cardapio", "text/html")]
    [InlineData("/cardapio/", "text/html")]
    [InlineData("/cardapio/cardapio.css", "text/css")]
    [InlineData("/cardapio/cardapio.js", "text/javascript")]
    [InlineData("/cardapio/visual.js", "text/javascript")]
    [InlineData("/cardapio/img/banner.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/calabresa-480.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/calabresa-1448.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/marguerita-480.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/marguerita-1448.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/quatro-queijos-480.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/quatro-queijos-1448.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/frango-com-catupiry-480.webp", "image/webp")]
    [InlineData("/cardapio/img/pizzas/frango-com-catupiry-1448.webp", "image/webp")]
    [InlineData("/cardapio/img/ilustracao.svg", "image/svg+xml")]
    [InlineData("/cardapio/fontes/gelasio.woff2", "font/woff2")]
    public async Task Cardapio_abre_sem_login(string caminho, string tipo)
    {
        var resposta = await _http.GetAsync(caminho);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(tipo, resposta.Content.Headers.ContentType!.MediaType);
    }

    [Theory]
    [InlineData("/cardapio", true)]
    [InlineData("/cardapio/cardapio.css", true)]
    [InlineData("/cardapio/cardapio.js", true)]
    [InlineData("/cardapio/img/banner.webp", false)] // Já é um formato comprimido.
    [InlineData("/api/produtos", false)]
    [InlineData("/login.html", false)] // A compressão vale só para a área do cliente.
    public async Task Comprime_somente_os_textos_do_cardapio(string caminho, bool comprimido)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Get, caminho);
        requisicao.Headers.Add("Accept-Encoding", "br, gzip");
        var resposta = await _http.SendAsync(requisicao);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(comprimido, resposta.Content.Headers.ContentEncoding.Contains("br"));
    }

    [Theory]
    [InlineData("/cardapio/nao-existe")]
    [InlineData("/cardapio/app.js")]
    [InlineData("/cardapio/../app.js")]
    [InlineData("/cardapio/..%2fapp.js")]
    [InlineData("/cardapio/%2e%2e/index.html")]
    [InlineData("/cardapio-falso")]
    public async Task Cardapio_nao_da_acesso_ao_painel(string caminho) =>
        Assert.NotEqual(HttpStatusCode.OK, (await _http.GetAsync(caminho)).StatusCode);

    [Fact]
    public async Task Pagina_do_cliente_nao_menciona_a_area_administrativa()
    {
        foreach (var arquivo in new[] { "", "/cardapio.js", "/visual.js", "/xau.js" })
        {
            var texto = await _http.GetStringAsync("/cardapio" + arquivo);
            Assert.DoesNotContain("login", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("api/pedidos", texto);
            Assert.DoesNotContain("api/painel", texto);
        }
    }

    [Fact]
    public async Task Produto_publico_traz_somente_os_campos_previstos()
    {
        using var json = JsonDocument.Parse(await _http.GetStringAsync("/api/produtos?incluirIndisponiveis=true"));
        Assert.Equal(4, json.RootElement.GetArrayLength());
        Assert.All(json.RootElement.EnumerateArray(), p => Assert.Equal(
            ["categoria", "descricao", "id", "ingredientes", "nome", "precos"],
            p.EnumerateObject().Select(c => c.Name).Order()));
    }

    [Fact]
    public async Task Produto_sem_preco_aparece_como_indisponivel_so_quando_pedido()
    {
        await api.NoBancoAsync(db => db.ProdutoPrecos.Where(p => p.ProdutoId == 2).ExecuteDeleteAsync());
        try
        {
            Assert.DoesNotContain(await ListarAsync(), p => p.Id == 2); // O painel continua sem ele.
            Assert.Empty((await ListarAsync("?incluirIndisponiveis=true")).Single(p => p.Id == 2).Precos);
        }
        finally
        {
            await api.NoBancoAsync(async db =>
            {
                db.ProdutoPrecos.Add(new ProdutoPreco { ProdutoId = 2, TamanhoId = 1, Valor = 45m });
                await db.SaveChangesAsync();
            });
        }
    }

    [Fact]
    public async Task Produto_desativado_nunca_aparece()
    {
        await api.NoBancoAsync(db => db.Produtos.Where(p => p.Id == 3)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Ativo, false)));
        Assert.DoesNotContain(await ListarAsync("?incluirIndisponiveis=true"), p => p.Id == 3);
    }

    [Fact]
    public async Task Ingredientes_cadastrados_aparecem_em_ordem()
    {
        await api.NoBancoAsync(async db =>
        {
            var produto = await db.Produtos.SingleAsync(p => p.Id == 4);
            produto.Ingredientes.Add(new Ingrediente { Nome = "Zimbro" });
            produto.Ingredientes.Add(new Ingrediente { Nome = "Alho" });
            await db.SaveChangesAsync();
        });
        var produtos = await ListarAsync();
        Assert.Equal(["Alho", "Catupiry", "Frango desfiado", "Molho de tomate", "Mussarela", "Zimbro"],
            produtos.Single(p => p.Id == 4).Ingredientes);
        Assert.Single(produtos.Single(p => p.Id == 4).Precos);
        Assert.DoesNotContain("Alho", produtos.Single(p => p.Id == 1).Ingredientes);
    }

    [Fact]
    public async Task Dados_demonstrativos_mantem_nomes_e_precos()
    {
        var produtos = await ListarAsync();
        Assert.Equal([("Calabresa", 40m), ("Frango com catupiry", 48m), ("Marguerita", 45m), ("Quatro queijos", 50m)],
            produtos.Select(p => (p.Nome, p.Precos.Single().Valor)));
        Assert.All(produtos, p => Assert.False(string.IsNullOrWhiteSpace(p.Descricao)));
        Assert.Equal(["Calabresa", "Cebola", "Molho de tomate", "Mussarela", "Orégano"], produtos[0].Ingredientes);
    }
}
