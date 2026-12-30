using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoForno.Api.DTOs;
using DoForno.Api.Models;
using DoForno.Api.Services.Assistente;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DoForno.Tests;

/// <summary>Conversas com o Xau pela API, sem login, como um cliente faria.</summary>
public class AssistenteTests(ApiFixture api) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    private const string Calabresa = "Calabresa", Marguerita = "Marguerita", Queijos = "Quatro queijos", Frango = "Frango com catupiry";
    private readonly HttpClient _http = api.CriarNavegador();

    public Task InitializeAsync() => api.LimparAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<RespostaAssistente> DizerAsync(string mensagem, ContextoConversa? contexto = null)
    {
        var resposta = await _http.PostAsJsonAsync("/api/assistente/mensagem", new { mensagem, contexto });
        Assert.True(resposta.IsSuccessStatusCode, $"{mensagem}: {await resposta.Content.ReadAsStringAsync()}");
        var lida = (await resposta.Content.ReadFromJsonAsync<RespostaAssistente>())!;
        return lida with { Texto = lida.Texto.Replace('\u00a0', ' ') }; // "R$ 40,00" usa espaço fixo.
    }

    private async Task<RespostaAssistente> ConversarAsync(params string[] mensagens)
    {
        RespostaAssistente? ultima = null;
        foreach (var mensagem in mensagens) ultima = await DizerAsync(mensagem, ultima?.Contexto);
        return ultima!;
    }

    private static string[] Nomes(RespostaAssistente resposta) => [.. resposta.Pizzas.Select(p => p.Nome)];

    /* As frases pedidas */

    [Theory]
    [InlineData("Quero uma pizza de queijo", Queijos)]
    [InlineData("Tenho apenas 40 reais", Calabresa)]
    [InlineData("Não gosto de cebola", Marguerita, Frango, Queijos)]
    [InlineData("Qual é a pizza mais barata?", Calabresa)]
    [InlineData("Quero uma pizza sem carne", Marguerita, Queijos)]
    [InlineData("Quero frango sem cebola por até 50 reais", Frango)]
    // Outras formas de dizer
    [InlineData("QUERO FRANGO!!! 🍕", Frango)]
    [InlineData("tem algo c/ gorgonsola?", Queijos)] // Erro de digitação.
    [InlineData("margherita", Marguerita)]
    [InlineData("quero uma 4 queijos", Queijos)]
    [InlineData("sou vegetariana", Marguerita, Queijos)]
    [InlineData("sem carne e sem tomate", Queijos)]
    [InlineData("não gosto de cebola, mas quero queijo", Queijos)]
    [InlineData("não quero gastar mais de 45", Calabresa, Marguerita)]
    [InlineData("menos de 48 reais", Calabresa, Marguerita)]
    [InlineData("entre 40 e 45 reais", Calabresa, Marguerita)]
    [InlineData("tenho quarenta e cinco reais", Calabresa, Marguerita)]
    [InlineData("até R$ 45,00", Calabresa, Marguerita)]
    [InlineData("qual não tem cebola?", Marguerita, Frango, Queijos)]
    [InlineData("qualquer coisa menos calabresa", Marguerita, Frango, Queijos)]
    public async Task Recomenda_exatamente(string mensagem, params string[] esperadas)
    {
        var resposta = await DizerAsync(mensagem);
        if (mensagem.StartsWith("qualquer coisa")) Assert.Contains(Calabresa.ToLowerInvariant(), resposta.Contexto.Evitados);
        Assert.Equal(esperadas, Nomes(resposta));
    }

    [Fact]
    public async Task Precos_e_descricoes_vem_do_banco()
    {
        await api.NoBancoAsync(db => db.ProdutoPrecos.Where(p => p.ProdutoId == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Valor, 41.5m)));
        var pizza = Assert.Single((await DizerAsync("Qual é a pizza mais barata?")).Pizzas);
        Assert.Equal(41.5m, pizza.Preco);
        Assert.Null(pizza.PrecoOriginal);
        Assert.Equal(("Grande", 8), (pizza.Tamanho, pizza.Fatias));
        Assert.Contains("cebola", pizza.Descricao);
        Assert.Contains("R$ 41,50", (await DizerAsync("quanto custa a calabresa?")).Texto);
    }

    /* Promoções */

    private Task PromoverAsync(int produtoId, TipoDesconto tipo, decimal desconto, int inicio = -1, int fim = 1, bool ativa = true) =>
        api.NoBancoAsync(async db =>
        {
            var agora = RelogioDeTeste.Inicio.UtcDateTime;
            var promocao = new Promocao
            {
                Nome = $"Promo {produtoId}", TipoDesconto = tipo, Desconto = desconto, Ativa = ativa,
                InicioUtc = agora.AddDays(inicio), FimUtc = agora.AddDays(fim)
            };
            promocao.Produtos.Add(await db.Produtos.SingleAsync(p => p.Id == produtoId));
            db.Promocoes.Add(promocao);
            await db.SaveChangesAsync();
        });

    [Fact]
    public async Task Sem_promocao_ativa_nao_inventa()
    {
        await PromoverAsync(1, TipoDesconto.Percentual, 10, inicio: -5, fim: -1); // Encerrada.
        await PromoverAsync(2, TipoDesconto.Percentual, 10, inicio: 1, fim: 5);   // Futura.
        await PromoverAsync(3, TipoDesconto.Percentual, 10, ativa: false);        // Desligada.
        var resposta = await DizerAsync("Tem promoção?");
        Assert.Empty(resposta.Pizzas);
        Assert.StartsWith("Não há promoções ativas", resposta.Texto);
    }

    [Fact]
    public async Task Promocao_ativa_muda_o_preco_e_conta_no_orcamento()
    {
        await PromoverAsync(3, TipoDesconto.Percentual, 10);
        await PromoverAsync(3, TipoDesconto.ValorFixo, 10);
        var pizza = Assert.Single((await DizerAsync("Tem promoção?")).Pizzas);
        Assert.Equal((Queijos, 40m, 50m), (pizza.Nome, pizza.Preco, pizza.PrecoOriginal)); // O melhor desconto; não somam.
        Assert.Equal([Queijos, Calabresa], Nomes(await DizerAsync("Tenho apenas 40 reais")));
        Assert.Empty((await ConversarAsync("sem gorgonzola", "tem promoção?")).Pizzas);
    }

    [Fact]
    public async Task Desconto_maior_que_o_preco_e_ignorado()
    {
        await PromoverAsync(1, TipoDesconto.ValorFixo, 60);
        Assert.Equal(40m, (await DizerAsync("Qual é a pizza mais barata?")).Pizzas.Single().Preco);
    }

    /* Surpresa */

    [Fact]
    public async Task Surpresa_varia_e_respeita_as_restricoes()
    {
        var contexto = (await DizerAsync("sem cebola e até 48 reais")).Contexto;
        var sorteadas = new HashSet<string>();
        for (var i = 0; i < 40; i++) sorteadas.Add(Assert.Single((await DizerAsync("Surpreenda-me", contexto)).Pizzas).Nome);
        Assert.Equal([Frango, Marguerita], sorteadas.Order());
    }

    [Fact]
    public async Task Surpresa_nao_repete_enquanto_houver_outra()
    {
        ContextoConversa? contexto = null;
        var vistas = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            var resposta = await DizerAsync("Surpreenda-me", contexto);
            vistas.AddRange(Nomes(resposta));
            contexto = resposta.Contexto;
        }
        Assert.Equal(4, vistas.Distinct().Count());
    }

    /* Restrições impossíveis: nunca oferecer algo que as desrespeite */

    [Theory]
    [InlineData("sem queijo")]
    [InlineData("sou vegana")]
    [InlineData("não quero mussarela")]
    [InlineData("sem lactose")]
    public async Task Restricao_sem_opcao_nao_recomenda(string mensagem)
    {
        var resposta = await DizerAsync(mensagem);
        Assert.Empty(resposta.Pizzas);
        Assert.Contains("Nenhuma das nossas pizzas atende", resposta.Texto);
        Assert.Empty((await DizerAsync("Surpreenda-me", resposta.Contexto)).Pizzas);
        Assert.Empty((await DizerAsync("Qual é a mais barata?", resposta.Contexto)).Pizzas);
    }

    [Theory]
    [InlineData("Quero calabresa sem carne", "A Calabresa leva carne", Marguerita, Queijos)]
    [InlineData("Quero calabresa sem cebola", "A Calabresa leva cebola", Marguerita, Frango, Queijos)]
    [InlineData("Quero frango por até 40 reais", "custa R$ 48,00 e passa do seu limite", Calabresa)]
    [InlineData("Quero pizza de camarão", "Não encontrei pizza com camarão", Calabresa, Marguerita, Frango)]
    public async Task Desejo_impossivel_explica_e_oferece_alternativa(string mensagem, string motivo, params string[] alternativas)
    {
        var resposta = await DizerAsync(mensagem);
        Assert.Contains(motivo, resposta.Texto);
        Assert.Equal(alternativas, Nomes(resposta));
    }

    [Fact]
    public async Task Orcamento_baixo_diz_o_menor_preco()
    {
        var resposta = await DizerAsync("tenho 20 reais e não gosto de cebola");
        Assert.Contains("Não encontrei pizza sem cebola por até R$ 20,00", resposta.Texto);
        Assert.Equal([Marguerita], Nomes(resposta));
    }

    /* Alérgenos */

    [Theory]
    [InlineData("tem glúten?")]
    [InlineData("sou celíaco")]
    [InlineData("sou alérgico a amendoim")]
    [InlineData("tenho alergia")]
    public async Task Alergeno_sem_cadastro_nao_recomenda_e_orienta(string mensagem)
    {
        var resposta = await DizerAsync(mensagem);
        Assert.Empty(resposta.Pizzas);
        Assert.Contains(Redator.AvisoDeAlergia, resposta.Texto);
    }

    [Fact]
    public async Task Alergia_a_ingrediente_cadastrado_filtra_e_mantem_o_aviso()
    {
        var resposta = await DizerAsync("tenho alergia a cebola");
        Assert.DoesNotContain(Calabresa, Nomes(resposta));
        Assert.NotEmpty(resposta.Pizzas);
        Assert.Contains(Redator.AvisoDeAlergia, resposta.Texto);
        Assert.Contains(Redator.AvisoDeAlergia, (await DizerAsync("Surpreenda-me", resposta.Contexto)).Texto);
        Assert.Empty((await ConversarAsync("sou celíaca", "Surpreenda-me")).Pizzas);
    }

    [Fact]
    public async Task Ingrediente_desconhecido_e_avisado_em_vez_de_ignorado()
    {
        Assert.Contains("Não encontrei jilo entre os ingredientes", (await DizerAsync("quero uma pizza sem jiló")).Texto);
        Assert.Empty((await DizerAsync("sem pressa")).Contexto.Evitados);
        Assert.False((await DizerAsync("não tenho alergia")).Contexto.Alergia);
    }

    /* Contexto */

    [Fact]
    public async Task Contexto_acumula_restricoes_e_troca_desejos()
    {
        var resposta = await ConversarAsync("não gosto de cebola", "até 48 reais", "quero frango");
        Assert.Equal([Frango], Nomes(resposta));
        Assert.Contains("sem cebola e até R$ 48,00 por pizza", resposta.Texto);

        resposta = await DizerAsync("agora prefiro queijo", resposta.Contexto);
        Assert.Equal([Marguerita, Frango], Nomes(resposta)); // A Quatro queijos passa do orçamento.

        resposta = await DizerAsync("pode ser com cebola", resposta.Contexto);
        Assert.Equal([Calabresa], Nomes(resposta)); // O pedido mais recente vence.
    }

    [Fact]
    public async Task Pergunta_do_orcamento_aceita_so_o_numero()
    {
        var pergunta = await DizerAsync("Quero economizar");
        Assert.Equal([Calabresa, Marguerita, Frango], Nomes(pergunta));
        Assert.Equal(Pergunta.Orcamento, pergunta.Contexto.Aguardando);
        Assert.Equal([Calabresa], Nomes(await DizerAsync("uns 42", pergunta.Contexto)));
    }

    [Fact]
    public async Task Ingredientes_fala_da_ultima_pizza_mostrada()
    {
        Assert.Contains("parmesão", (await ConversarAsync("quero de queijo", "o que vem nela?")).Texto);
        Assert.Contains("manjericão", (await DizerAsync("quais os ingredientes da marguerita?")).Texto);
    }

    [Theory]
    [InlineData("a marguerita leva carne?", Marguerita, "manjericão, molho de tomate, mussarela e tomate")]
    [InlineData("a calabresa tem cebola?", Calabresa, "cebola")]
    public async Task Pergunta_sobre_a_pizza_mostra_os_ingredientes_dela(string mensagem, string pizza, string trecho)
    {
        var resposta = await DizerAsync(mensagem);
        Assert.Equal([pizza], Nomes(resposta));
        Assert.Contains(trecho, resposta.Texto);
        Assert.Empty(resposta.Contexto.Desejados);
    }

    [Fact]
    public async Task Dois_sabores_mostram_os_dois()
    {
        var resposta = await DizerAsync("quero calabresa e marguerita");
        Assert.Equal([Calabresa, Marguerita], Nomes(resposta));
        Assert.Contains("parte do que você pediu", resposta.Texto);
        Assert.Equal([Marguerita], Nomes(await DizerAsync("quero calabresa e marguerita, sem cebola")));
    }

    [Theory]
    [InlineData("oi, quero uma pizza")]
    [InlineData("somos 4 pessoas")]
    public async Task Pedido_vago_recebe_uma_pergunta(string mensagem) =>
        Assert.Equal(Pergunta.Preferencia, (await DizerAsync(mensagem)).Contexto.Aguardando);

    [Fact]
    public async Task Outra_opcao_nao_repete()
    {
        var primeira = await DizerAsync("sem cebola e até 48 reais");
        var surpresa = await DizerAsync("Surpreenda-me", primeira.Contexto with { Mostrados = [2] });
        Assert.Equal([Frango], Nomes(surpresa));
        Assert.Equal([Queijos], Nomes(await DizerAsync("quero outra opção", new ContextoConversa { Mostrados = [1, 2, 4] })));
    }

    [Fact]
    public async Task Reiniciar_apaga_o_contexto()
    {
        var resposta = await ConversarAsync("sem carne", "Reiniciar atendimento");
        Assert.True(resposta.Reiniciada);
        Assert.Equal(Redator.BoasVindas, resposta.Texto);
        Assert.Empty(resposta.Contexto.Evitados);
        Assert.Equal(4, (await DizerAsync("Ver cardápio", resposta.Contexto)).Pizzas.Count);
    }

    [Fact]
    public async Task Recomendar_sem_pistas_pergunta_antes()
    {
        var pergunta = await DizerAsync("Me recomende uma pizza");
        Assert.Empty(pergunta.Pizzas);
        Assert.Contains("Quero frango", pergunta.Sugestoes);
        Assert.Single((await DizerAsync("não sei", pergunta.Contexto)).Pizzas);
    }

    /* Mensagens desconhecidas e assuntos fora do cardápio */

    [Fact]
    public async Task Mensagens_desconhecidas_recebem_respostas_diferentes()
    {
        var textos = new List<string>();
        ContextoConversa? contexto = null;
        foreach (var mensagem in new[] { "asdf qwer", "🍕🍕", "???", "blá" })
        {
            var resposta = await DizerAsync(mensagem, contexto);
            Assert.Empty(resposta.Pizzas);
            Assert.NotEmpty(resposta.Sugestoes);
            textos.Add(resposta.Texto);
            contexto = resposta.Contexto;
        }
        Assert.Equal(3, textos.Distinct().Count());
        Assert.Equal(0, (await DizerAsync("oi", contexto)).Contexto.NaoEntendidas);
    }

    [Theory]
    [InlineData("quero fazer um pedido", "Ainda não faço pedidos")]
    [InlineData("vocês entregam?", "Não tenho essa informação")]
    [InlineData("aceita pix?", "Não tenho essa informação")]
    [InlineData("posso tirar a cebola da calabresa?", "Não tenho essa informação")]
    [InlineData("tem coca cola?", "Não tenho essa informação")]
    [InlineData("você é um robô?", "assistente virtual")]
    public async Task Assuntos_fora_do_alcance_sao_encaminhados(string mensagem, string trecho) =>
        Assert.Contains(trecho, (await DizerAsync(mensagem)).Texto);

    /* Disponibilidade e cadastro incompleto */

    [Fact]
    public async Task Produto_indisponivel_ou_desativado_nunca_e_recomendado()
    {
        await api.NoBancoAsync(db => db.Produtos.Where(p => p.Id == 1).ExecuteUpdateAsync(s => s.SetProperty(p => p.Ativo, false)));
        await api.NoBancoAsync(db => db.ProdutoPrecos.Where(p => p.ProdutoId == 4).ExecuteDeleteAsync());
        try
        {
            Assert.Equal([Marguerita, Queijos], Nomes(await DizerAsync("Ver cardápio")));
            Assert.Equal([Marguerita], Nomes(await DizerAsync("Qual é a pizza mais barata?")));
            var frango = await DizerAsync("quero frango");
            Assert.StartsWith("A Frango com catupiry está indisponível no momento.", frango.Texto);
            Assert.DoesNotContain(Frango, Nomes(frango));
            Assert.Empty((await DizerAsync("quanto custa a de frango?")).Pizzas);
            Assert.DoesNotContain("Quero frango", (await DizerAsync("Me recomende uma pizza")).Sugestoes);

            await api.NoBancoAsync(db => db.Produtos.ExecuteUpdateAsync(s => s.SetProperty(p => p.Ativo, false)));
            Assert.Contains("não encontrei pizzas disponíveis", (await DizerAsync("Surpreenda-me")).Texto);
        }
        finally
        {
            await api.NoBancoAsync(async db =>
            {
                db.ProdutoPrecos.Add(new ProdutoPreco { ProdutoId = 4, TamanhoId = 1, Valor = 48m });
                await db.SaveChangesAsync();
            });
        }
    }

    [Fact]
    public async Task Sem_ingredientes_cadastrados_nao_promete_nada()
    {
        // É a situação do banco antes da migration dos ingredientes.
        await api.NoBancoAsync(db => db.Database.ExecuteSqlRawAsync("DELETE FROM produto_ingredientes"));
        try
        {
            var resposta = await DizerAsync("quero uma pizza sem carne");
            Assert.Empty(resposta.Pizzas);
            Assert.Contains("Não tenho informações suficientes", resposta.Texto);
            Assert.Contains("Ainda não tenho os ingredientes", (await DizerAsync("o que vem na calabresa?")).Texto);
            Assert.Equal([Calabresa], Nomes(await DizerAsync("Tenho apenas 40 reais")));
        }
        finally
        {
            await api.NoBancoAsync(async db =>
            {
                foreach (var (produto, ingredientes) in new (int, int[])[] { (1, [1, 2, 3, 4, 5]), (2, [1, 2, 6, 7]), (3, [2, 8, 9, 10]), (4, [1, 2, 11, 12]) })
                    foreach (var ingrediente in ingredientes)
                        await db.Database.ExecuteSqlAsync($"INSERT INTO produto_ingredientes (ProdutoId, IngredienteId) VALUES ({produto}, {ingrediente})");
            });
        }
    }

    /* Botões */

    [Fact]
    public async Task Todo_botao_oferecido_e_entendido()
    {
        var pendentes = new Queue<(string Texto, ContextoConversa? Contexto)>(
            AssistenteService.Botoes.Iniciais.Select(b => (b, (ContextoConversa?)null)));
        var vistos = new HashSet<string>();
        while (pendentes.TryDequeue(out var botao))
        {
            if (!vistos.Add(botao.Texto)) continue;
            var resposta = await DizerAsync(botao.Texto, botao.Contexto);
            Assert.True(resposta.Contexto.NaoEntendidas == 0, botao.Texto);
            Assert.Contains("Reiniciar atendimento", resposta.Reiniciada ? ["Reiniciar atendimento"] : resposta.Sugestoes);
            foreach (var proximo in resposta.Sugestoes) pendentes.Enqueue((proximo, resposta.Contexto));
        }
        Assert.True(vistos.Count >= 10);
    }

    [Fact]
    public async Task Pagina_e_api_usam_a_mesma_mensagem_inicial()
    {
        var pagina = await _http.GetStringAsync("/cardapio/xau.js");
        Assert.All(Redator.BoasVindas.Split('\n'), linha => Assert.Contains(linha, pagina));
        Assert.All(AssistenteService.Botoes.Iniciais, botao => Assert.Contains($"'{botao}'", pagina));
    }

    /* Segurança e validação */

    [Theory]
    [InlineData("""{"mensagem":""}""")]
    [InlineData("""{"mensagem":"   "}""")]
    [InlineData("""{}""")]
    [InlineData("""{"mensagem":"oi","contexto":{"orcamento":-5}}""")]
    [InlineData("""{"mensagem":"oi","contexto":{"aguardando":"Senha"}}""")]
    [InlineData("""não é json""")]
    public async Task Entrada_invalida_recebe_400(string corpo)
    {
        var resposta = await _http.PostAsync("/api/assistente/mensagem",
            new StringContent(corpo, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Mensagem_tem_limite_de_300_caracteres()
    {
        await DizerAsync(new string('a', 300));
        var longa = await _http.PostAsJsonAsync("/api/assistente/mensagem", new { mensagem = new string('a', 301) });
        Assert.Equal(HttpStatusCode.BadRequest, longa.StatusCode);
        var evitados = Enumerable.Repeat("cebola", 21);
        var contexto = await _http.PostAsJsonAsync("/api/assistente/mensagem", new { mensagem = "oi", contexto = new { evitados } });
        Assert.Equal(HttpStatusCode.BadRequest, contexto.StatusCode);
    }

    [Fact]
    public async Task Contexto_adulterado_nao_aparece_na_resposta()
    {
        var resposta = await DizerAsync("Surpreenda-me", new ContextoConversa { Evitados = ["<script>alert(1)</script>", null!, "cebola"] });
        Assert.Equal(["cebola"], resposta.Contexto.Evitados);
        Assert.DoesNotContain("script", resposta.Texto);
    }

    [Fact]
    public async Task Resposta_traz_somente_os_campos_previstos_e_nao_grava_nada()
    {
        await (await api.CriarNavegadorAutenticadoAsync()).GetAsync("/api/pedidos");
        var http = await _http.PostAsJsonAsync("/api/assistente/mensagem", new { mensagem = "quantos pedidos e qual o faturamento?" });
        using var json = JsonDocument.Parse(await http.Content.ReadAsStringAsync());
        Assert.Equal(["contexto", "pizzas", "reiniciada", "sugestoes", "texto"],
            json.RootElement.EnumerateObject().Select(c => c.Name).Order());
        Assert.False(http.Headers.Contains("Set-Cookie"));
        await api.NoBancoAsync(async db => Assert.Equal(0, await db.Pedidos.CountAsync()));
    }

    [Fact]
    public void So_o_assistente_dispensa_o_token_csrf()
    {
        var dispensados = api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IgnoreAntiforgeryTokenAttribute>() is not null)
            .Select(e => e.RoutePattern.RawText);
        Assert.Equal(["api/assistente/mensagem"], dispensados);
    }

    [Fact]
    public async Task Excesso_de_mensagens_recebe_429()
    {
        using var limitada = api.WithWebHostBuilder(b => b.UseSetting("Assistente:MensagensPorMinuto", "3"));
        var http = limitada.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/api/assistente/mensagem", new { mensagem = "oi" })).StatusCode);
        var recusada = await http.PostAsJsonAsync("/api/assistente/mensagem", new { mensagem = "oi" });
        Assert.Equal(HttpStatusCode.TooManyRequests, recusada.StatusCode);
        Assert.Equal("60", recusada.Headers.GetValues("Retry-After").Single());
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/produtos")).StatusCode); // O cardápio continua.
    }
}
