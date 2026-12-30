using System.Net;
using System.Net.Http.Json;
using DoForno.Api.Administracao;
using DoForno.Api.Data;
using DoForno.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DoForno.Tests;

/// <summary>Autenticação, autorização, CSRF, bloqueio e sessão.</summary>
public class AuthTests(ApiFixture api) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    public Task InitializeAsync() => api.LimparAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static Task<HttpResponseMessage> EntrarAsync(HttpClient http, string email, string senha) =>
        http.PostAsJsonAsync("/api/auth/login", new { email, senha });

    private async Task<HttpClient> NavegadorComTokenAsync()
    {
        var http = api.CriarNavegador();
        await ApiFixture.RenovarTokenAsync(http);
        return http;
    }

    private async Task<string> NovoAdministradorAsync()
    {
        var email = $"{Guid.NewGuid():N}@doforno.test";
        await api.CriarAdministradorAsync(email);
        return email;
    }

    private async Task ComUsuariosAsync(Func<UserManager<Usuario>, Task> acao)
    {
        await using var escopo = api.Services.CreateAsyncScope();
        await acao(escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>());
    }

    /* Autorização */

    [Fact]
    public async Task So_os_endpoints_previstos_sao_publicos()
    {
        // Percorre todas as rotas: um endpoint novo sem proteção faz este teste falhar.
        string[] publicos = ["GET api/auth/sessao", "GET api/health", "GET api/produtos",
            "POST api/assistente/mensagem", "POST api/auth/login"];
        var encontrados = new List<string>();
        var http = await NavegadorComTokenAsync();

        foreach (var rota in api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            var metodo = rota.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single();
            if (rota.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            {
                encontrados.Add($"{metodo} {rota.RoutePattern.RawText}");
                continue;
            }

            var caminho = "/" + rota.RoutePattern.RawText!.Replace("{id:int}", "1");
            var resposta = await http.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), caminho));
            Assert.True(resposta.StatusCode == HttpStatusCode.Unauthorized, $"{metodo} {caminho}: {resposta.StatusCode}");
        }

        Assert.Equal(publicos, encontrados.Order());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/app.js")]
    [InlineData("/APP.JS")]
    [InlineData("/arquivo-que-nao-existe")]
    public async Task Sem_sessao_o_painel_leva_ao_login(string caminho)
    {
        var resposta = await api.CriarNavegador().GetAsync(caminho);
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/login.html", resposta.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/login.html")]
    [InlineData("/login.js")]
    [InlineData("/api.js")]
    [InlineData("/style.css")]
    [InlineData("/api/produtos")]
    [InlineData("/api/health")]
    public async Task Login_e_cardapio_abrem_sem_sessao(string caminho) =>
        Assert.Equal(HttpStatusCode.OK, (await api.CriarNavegador().GetAsync(caminho)).StatusCode);

    [Fact]
    public async Task Conta_sem_o_perfil_de_administrador_recebe_403()
    {
        const string email = "sem.perfil@doforno.test";
        await ComUsuariosAsync(async usuarios => Assert.True(
            (await usuarios.CreateAsync(new Usuario { UserName = email, Email = email }, ApiFixture.Senha)).Succeeded));

        var http = await api.CriarNavegadorAutenticadoAsync(email);
        Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync("/api/painel")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync("/")).StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/register")]
    [InlineData("/api/auth/usuarios")]
    [InlineData("/register")]
    public async Task Nao_existe_cadastro_publico(string caminho)
    {
        var http = await NavegadorComTokenAsync();
        var resposta = await http.PostAsJsonAsync(caminho, new { email = "x@x.test", senha = ApiFixture.Senha });
        Assert.False(resposta.IsSuccessStatusCode);
    }

    /* Login, cookie e logout */

    [Fact]
    public async Task Login_cria_sessao_com_cookie_protegido()
    {
        var http = await NavegadorComTokenAsync();
        var resposta = await EntrarAsync(http, ApiFixture.Email.ToUpperInvariant(), ApiFixture.Senha);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        var cookie = Assert.Single(resposta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-DoForno.Sessao="));
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.DoesNotContain("expires", cookie); // Some ao fechar o navegador.

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/painel")).StatusCode);
        var sessao = await ApiFixture.RenovarTokenAsync(http);
        Assert.True(sessao.Autenticado);
        Assert.Equal(ApiFixture.Email, sessao.Email);
    }

    [Fact]
    public async Task Senha_errada_e_conta_inexistente_recebem_a_mesma_resposta()
    {
        var http = await NavegadorComTokenAsync();
        var errada = await EntrarAsync(http, await NovoAdministradorAsync(), "senha errada qualquer");
        var inexistente = await EntrarAsync(http, "ninguem@doforno.test", "senha errada qualquer");

        Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal(await TituloAsync(errada), await TituloAsync(inexistente));
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/painel")).StatusCode);

        static async Task<string> TituloAsync(HttpResponseMessage r) =>
            (await r.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>())!.Title!;
    }

    [Theory]
    [InlineData("", "x")]
    [InlineData("nao-e-email", "x")]
    [InlineData("a@doforno.test", "")]
    public async Task Login_com_dados_invalidos_recebe_400(string email, string senha) =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await EntrarAsync(await NavegadorComTokenAsync(), email, senha)).StatusCode);

    [Fact]
    public async Task Logout_encerra_a_sessao()
    {
        var http = await api.CriarNavegadorAutenticadoAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync("/api/auth/logout", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/painel")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await http.GetAsync("/")).StatusCode);
    }

    /* Expiração */

    [Fact]
    public async Task Sessao_vence_em_12_horas_mesmo_com_uso_continuo()
    {
        var http = await api.CriarNavegadorAutenticadoAsync();

        // Um acesso por hora, como o painel aberto o dia todo.
        for (var hora = 1; hora < 12; hora++)
        {
            api.Relogio.Agora = RelogioDeTeste.Inicio.AddHours(hora);
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/painel")).StatusCode);
        }

        api.Relogio.Agora = RelogioDeTeste.Inicio.AddHours(12).AddMinutes(1);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/painel")).StatusCode);
    }

    [Fact]
    public async Task Trocar_a_senha_derruba_as_sessoes_abertas()
    {
        var email = await NovoAdministradorAsync();
        var http = await api.CriarNavegadorAutenticadoAsync(email);
        await ComUsuariosAsync(async usuarios => Assert.True((await usuarios.ChangePasswordAsync(
            (await usuarios.FindByEmailAsync(email))!, ApiFixture.Senha, "outra frase bem longa")).Succeeded));

        api.Relogio.Agora = RelogioDeTeste.Inicio.AddMinutes(6);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/painel")).StatusCode);
    }

    /* CSRF */

    [Fact]
    public async Task Envio_sem_token_csrf_e_recusado()
    {
        var http = await api.CriarNavegadorAutenticadoAsync();
        http.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");

        var resposta = await http.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("\"codigo\":\"csrf\"", await resposta.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/painel")).StatusCode); // Continua logado.
    }

    [Fact]
    public async Task Token_csrf_de_outra_sessao_e_recusado()
    {
        var vitima = await api.CriarNavegadorAutenticadoAsync();
        var invasor = await NavegadorComTokenAsync();

        vitima.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        vitima.DefaultRequestHeaders.Add("X-CSRF-TOKEN", invasor.DefaultRequestHeaders.GetValues("X-CSRF-TOKEN"));
        Assert.Equal(HttpStatusCode.BadRequest, (await vitima.PostAsync("/api/auth/logout", null)).StatusCode);
    }

    [Fact]
    public async Task Login_tambem_exige_token_csrf() =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await EntrarAsync(api.CriarNavegador(), ApiFixture.Email, ApiFixture.Senha)).StatusCode);

    /* Tentativas excessivas */

    [Fact]
    public async Task Cinco_erros_bloqueiam_a_conta_por_10_minutos()
    {
        var email = await NovoAdministradorAsync();
        var http = await NavegadorComTokenAsync();
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync(http, email, "senha errada")).StatusCode);

        // Nem a senha certa entra durante o bloqueio.
        Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync(http, email, ApiFixture.Senha)).StatusCode);

        await ComUsuariosAsync(async usuarios =>
        {
            var usuario = (await usuarios.FindByEmailAsync(email))!;
            Assert.InRange(usuario.LockoutEnd!.Value - DateTimeOffset.UtcNow,
                TimeSpan.FromMinutes(9), TimeSpan.FromMinutes(10));
            await usuarios.SetLockoutEndDateAsync(usuario, DateTimeOffset.UtcNow.AddSeconds(-1)); // O tempo passou.
        });
        Assert.Equal(HttpStatusCode.NoContent, (await EntrarAsync(http, email, ApiFixture.Senha)).StatusCode);
    }

    [Fact]
    public async Task Muitas_tentativas_do_mesmo_endereco_recebem_429()
    {
        await using var limitada = api.WithWebHostBuilder(b => b.UseSetting("Login:TentativasPorMinuto", "3"));
        var http = limitada.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await ApiFixture.RenovarTokenAsync(http);

        // E-mails diferentes: o bloqueio por conta não pegaria este ataque.
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await EntrarAsync(http, $"a{i}@doforno.test", "x")).StatusCode);

        var resposta = await EntrarAsync(http, "a4@doforno.test", "x");
        Assert.Equal(HttpStatusCode.TooManyRequests, resposta.StatusCode);
        Assert.NotNull(resposta.Headers.RetryAfter);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/produtos")).StatusCode); // Só o login é limitado.
    }

    /* Contas */

    [Fact]
    public async Task Senha_e_guardada_somente_como_hash()
    {
        var a = await NovoAdministradorAsync();
        var b = await NovoAdministradorAsync();
        await api.NoBancoAsync(async db =>
        {
            var hashes = await db.Users.Where(u => u.Email == a || u.Email == b).Select(u => u.PasswordHash!).ToListAsync();
            Assert.Equal(2, hashes.Distinct().Count()); // Mesma senha, hashes diferentes por causa do sal.
            Assert.All(hashes, h =>
            {
                Assert.DoesNotContain(ApiFixture.Senha, h);
                var bytes = Convert.FromBase64String(h);
                Assert.Equal(1, bytes[0]); // Formato atual do Identity.
                Assert.Equal(210_000u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(5)));
            });
        });
    }

    [Theory]
    [InlineData("curta@doforno.test", "curta")]
    [InlineData("repetida@doforno.test", "aaaaaaaaaaaaaa")]
    [InlineData("nao-e-email", ApiFixture.Senha)]
    [InlineData(ApiFixture.Email, ApiFixture.Senha)] // Já existe.
    public async Task Comando_recusa_dados_invalidos_sem_gravar(string email, string senha)
    {
        await using var escopo = api.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var antes = await db.Users.CountAsync();

        Assert.NotEmpty(await CriarAdministrador.CriarAsync(escopo.ServiceProvider, email, senha));
        Assert.Equal(antes, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Paginas_enviam_cabecalhos_de_seguranca()
    {
        var resposta = await api.CriarNavegador().GetAsync("/login.html");
        Assert.Contains("frame-ancestors 'none'", resposta.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", resposta.Headers.GetValues("X-Content-Type-Options").Single());
    }
}
