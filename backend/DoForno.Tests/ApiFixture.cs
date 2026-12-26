using DoForno.Api.Data;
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

    public RelogioDeTeste Relogio { get; } = new();

    private string ArquivoSqlite => Path.Combine(Path.GetTempPath(), _nomeBanco + ".db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Fora de Development o User Secrets não é lido: os testes não alcançam o banco real.
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Relogio);
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(opcoes =>
            {
                if (_servidorMySql is null)
                    opcoes.UseSqlite($"Data Source={ArquivoSqlite};Pooling=False");
                else
                    opcoes.UseMySQL(new MySql.Data.MySqlClient.MySqlConnectionStringBuilder(_servidorMySql)
                    {
                        Database = _nomeBanco
                    }.ConnectionString);
            });
        });
    }

    public async Task InitializeAsync() => await NoBancoAsync(async db =>
    {
        if (_servidorMySql is null) await db.Database.EnsureCreatedAsync();
        else await db.Database.MigrateAsync();
    });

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
        await db.Produtos.ExecuteUpdateAsync(s => s.SetProperty(p => p.Ativo, true));
        await db.ProdutoPrecos.Where(p => p.ProdutoId == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Valor, 40m));
    });
}

public class RelogioDeTeste : TimeProvider
{
    /// <summary>Meio-dia de 26/12/2026 em Brasília.</summary>
    public static readonly DateTimeOffset Inicio = new(2026, 12, 26, 15, 0, 0, TimeSpan.Zero);

    public DateTimeOffset Agora { get; set; } = Inicio;

    public override DateTimeOffset GetUtcNow() => Agora;
}
