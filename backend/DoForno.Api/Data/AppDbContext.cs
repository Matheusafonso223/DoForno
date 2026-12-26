using DoForno.Api.Data.Configurations;
using DoForno.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Data;

/// <summary>Ponte entre os Models em C# e as tabelas do MySQL.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<int>, int>(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Tamanho> Tamanhos => Set<Tamanho>();
    public DbSet<ProdutoPreco> ProdutoPrecos => Set<ProdutoPreco>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<Promocao> Promocoes => Set<Promocao>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // Cria o modelo do Identity.
        modelBuilder.ConfigurarIdentidade();

        // Aplica todas as classes da pasta Data/Configurations.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
