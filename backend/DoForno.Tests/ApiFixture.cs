using System.Net.Http.Json;
using DoForno.Api.Administracao;
using DoForno.Api.Data;
using DoForno.Api.DTOs;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DoForno.Tests;

/// <summary>
/// Sobe a API em memória com um banco descartável. Usa SQLite por padrão. Com a variável
/// DOFORNO_TESTES_MYSQL, cria no servidor informado um banco de nome aleatório, aplica as
/// migrations e o apaga no fim. O banco indicado na variável é sempre ignorado.
/// </summary>
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _nomeBanco = $"doforno_teste_{Guid.NewGuid():N}";
    private readonly string? _servidorMySql = Environment.GetEnvironmentVariable("DOFORNO_TESTES_MYSQL");

    public const string Email = "equipe@doforno.test";
    public const string Senha = "frase longa de teste";

    /// <summary>Sessão pronta, para testes em que o login não é o assunto.</summary>
    public HttpClient Autenticado { get; private set; } = null!;

    public RelogioDeTeste Relogio { get; } = new();

    private string ArquivoSqlite => Path.Combine(Path.GetTempPath(), _nomeBanco + ".db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Fora de Development o User Secrets não é lido: os testes não alcançam o banco real.
        builder.UseEnvironment("Testing");
        // Limites altos: há testes próprios para eles.
        builder.UseSetting("Login:TentativasPorMinuto", "1000");
        builder.UseSetting("Assistente:MensagensPorMinuto", "10000");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Relogio);
            services.AddDataProtection().UseEphemeralDataProtectionProvider(); // Chaves só em memória.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(opcoes =>
            {
                if (_servidorMySql is null)
                    opcoes.UseSqlite($"Data Source={ArquivoSqlite};Pooling=False")
                        .ReplaceService<IModelCustomizer, ModeloParaSqlite>();
                else
                    opcoes.UseMySQL(new MySql.Data.MySqlClient.MySqlConnectionStringBuilder(_servidorMySql)
                    {
                        Database = _nomeBanco
                    }.ConnectionString);
            });
        });
    }

    public async Task InitializeAsync()
    {
        await NoBancoAsync(async db =>
        {
            if (_servidorMySql is null) await db.Database.EnsureCreatedAsync();
            else await db.Database.MigrateAsync();
        });
        await CriarAdministradorAsync(Email);
        Autenticado = await CriarNavegadorAutenticadoAsync();
    }

    public async Task CriarAdministradorAsync(string email)
    {
        await using var escopo = Services.CreateAsyncScope();
        Assert.Empty(await CriarAdministrador.CriarAsync(escopo.ServiceProvider, email, Senha));
    }

    /// <summary>Navegador sem sessão. Usa HTTPS porque os cookies só trafegam assim fora de Development.</summary>
    public HttpClient CriarNavegador() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    /// <summary>Navegador que já passou pelo login, com o token CSRF em todos os envios.</summary>
    public async Task<HttpClient> CriarNavegadorAutenticadoAsync(string email = Email)
    {
        var http = CriarNavegador();
        await RenovarTokenAsync(http);
        var resposta = await http.PostAsJsonAsync("/api/auth/login", new { email, senha = Senha });
        Assert.Equal(System.Net.HttpStatusCode.NoContent, resposta.StatusCode);
        await RenovarTokenAsync(http); // O token é outro depois do login.
        return http;
    }

    public static async Task<SessaoResponse> RenovarTokenAsync(HttpClient http)
    {
        var sessao = (await http.GetFromJsonAsync<SessaoResponse>("/api/auth/sessao"))!;
        http.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        http.DefaultRequestHeaders.Add("X-CSRF-TOKEN", sessao.TokenCsrf);
        return sessao;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await NoBancoAsync(db => db.Database.EnsureDeletedAsync());
        await base.DisposeAsync();
    }

    public async Task NoBancoAsync(Func<AppDbContext, Task> acao)
    {
        await using var escopo = Services.CreateAsyncScope();
        await acao(escopo.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>Volta ao cardápio inicial, sem pedidos.</summary>
    public Task LimparAsync() => NoBancoAsync(async db =>
    {
        Relogio.Agora = RelogioDeTeste.Inicio;
        await db.Pedidos.ExecuteDeleteAsync();
        await db.Promocoes.ExecuteDeleteAsync();
        await db.Produtos.ExecuteUpdateAsync(s => s.SetProperty(p => p.Ativo, true));
        await db.ProdutoPrecos.Where(p => p.ProdutoId == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Valor, 40m));
    });
}

/// <summary>
/// O SQLite guarda decimal como texto e, por isso, entende que 20 é maior que 100. Retira somente a
/// restrição afetada; no MySQL ela é testada como está.
/// </summary>
public class ModeloParaSqlite(ModelCustomizerDependencies dependencias) : RelationalModelCustomizer(dependencias)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        modelBuilder.Entity<DoForno.Api.Models.Promocao>().Metadata.RemoveCheckConstraint("CK_promocoes_Desconto");
    }
}

public class RelogioDeTeste : TimeProvider
{
    /// <summary>Meio-dia de 26/12/2026 em Brasília.</summary>
    public static readonly DateTimeOffset Inicio = new(2026, 12, 26, 15, 0, 0, TimeSpan.Zero);

    public DateTimeOffset Agora { get; set; } = Inicio;

    public override DateTimeOffset GetUtcNow() => Agora;
}
