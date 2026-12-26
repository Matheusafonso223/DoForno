using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("categorias");
        builder.Property(c => c.Nome).HasMaxLength(60);
        builder.HasIndex(c => c.Nome).IsUnique();

        // Cardápio inicial: gravado uma única vez, pela migration CardapioInicial.
        builder.HasData(new Categoria { Id = 1, Nome = "Pizzas", Ordem = 1 });
    }
}
