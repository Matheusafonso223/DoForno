using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Data;

/// <summary>Ponte entre os Models em C# e as tabelas do MySQL.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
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
        // Aplica todas as classes da pasta Data/Configurations.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
