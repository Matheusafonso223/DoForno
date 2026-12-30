using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class IngredienteConfiguration : IEntityTypeConfiguration<Ingrediente>
{
    public void Configure(EntityTypeBuilder<Ingrediente> builder)
    {
        builder.ToTable("ingredientes");
        builder.Property(i => i.Nome).HasMaxLength(60);
        builder.HasIndex(i => i.Nome).IsUnique();

        // Dados demonstrativos, usados pelo assistente. Confira com as receitas reais antes de publicar.
        builder.HasData(
            new Ingrediente { Id = 1, Nome = "Molho de tomate" },
            new Ingrediente { Id = 2, Nome = "Mussarela", ContemLactose = true },
            new Ingrediente { Id = 3, Nome = "Calabresa", ContemCarne = true },
            new Ingrediente { Id = 4, Nome = "Cebola" },
            new Ingrediente { Id = 5, Nome = "Orégano" },
            new Ingrediente { Id = 6, Nome = "Tomate" },
            new Ingrediente { Id = 7, Nome = "Manjericão" },
            new Ingrediente { Id = 8, Nome = "Parmesão", ContemLactose = true },
            new Ingrediente { Id = 9, Nome = "Provolone", ContemLactose = true },
            new Ingrediente { Id = 10, Nome = "Gorgonzola", ContemLactose = true },
            new Ingrediente { Id = 11, Nome = "Frango desfiado", ContemCarne = true },
            new Ingrediente { Id = 12, Nome = "Catupiry", ContemLactose = true });
    }
}
