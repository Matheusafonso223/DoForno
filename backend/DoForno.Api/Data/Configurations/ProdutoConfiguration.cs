using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class ProdutoConfiguration : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> builder)
    {
        builder.ToTable("produtos");
        builder.Property(p => p.Nome).HasMaxLength(80);
        builder.Property(p => p.Descricao).HasMaxLength(300);
        builder.HasIndex(p => p.Nome).IsUnique();

        // Restrict: o banco recusa excluir uma categoria que ainda tem produtos.
        builder.HasOne(p => p.Categoria)
            .WithMany(c => c.Produtos)
            .HasForeignKey(p => p.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Muitos para muitos: a tabela de ligação guarda os pares produto e ingrediente.
        // Excluir um ingrediente em uso é recusado, pois mudaria as recomendações.
        builder.HasMany(p => p.Ingredientes)
            .WithMany(i => i.Produtos)
            .UsingEntity(
                "produto_ingredientes",
                direita => direita.HasOne(typeof(Ingrediente)).WithMany()
                    .HasForeignKey("IngredienteId").OnDelete(DeleteBehavior.Restrict),
                esquerda => esquerda.HasOne(typeof(Produto)).WithMany()
                    .HasForeignKey("ProdutoId").OnDelete(DeleteBehavior.Cascade),
                ligacao => ligacao.HasKey("ProdutoId", "IngredienteId"));

        // Os mesmos nomes usados no painel (frontend/app.js).
        builder.HasData(
            new Produto { Id = 1, Nome = "Calabresa", CategoriaId = 1 },
            new Produto { Id = 2, Nome = "Marguerita", CategoriaId = 1 },
            new Produto { Id = 3, Nome = "Quatro queijos", CategoriaId = 1 },
            new Produto { Id = 4, Nome = "Frango com catupiry", CategoriaId = 1 });
    }
}
