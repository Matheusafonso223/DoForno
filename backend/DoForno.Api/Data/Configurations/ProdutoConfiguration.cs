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
                ligacao =>
                {
                    ligacao.HasKey("ProdutoId", "IngredienteId");

                    // Dados demonstrativos: ingredientes de cada pizza do cardápio inicial.
                    (int Produto, int[] Ingredientes)[] receitas =
                    [
                        (1, [1, 2, 3, 4, 5]),  // Calabresa
                        (2, [1, 2, 6, 7]),     // Marguerita
                        (3, [2, 8, 9, 10]),    // Quatro queijos
                        (4, [1, 2, 11, 12])    // Frango com catupiry
                    ];
                    ligacao.HasData(receitas.SelectMany(r => r.Ingredientes.Select(
                        ingrediente => new { ProdutoId = r.Produto, IngredienteId = ingrediente })));
                });

        // Os mesmos nomes usados no painel (frontend/app.js).
        builder.HasData(
            new Produto { Id = 1, Nome = "Calabresa", CategoriaId = 1, Descricao = "Calabresa com cebola e orégano, sobre molho de tomate e mussarela." },
            new Produto { Id = 2, Nome = "Marguerita", CategoriaId = 1, Descricao = "Tomate e manjericão, sobre molho de tomate e mussarela." },
            new Produto { Id = 3, Nome = "Quatro queijos", CategoriaId = 1, Descricao = "Mussarela, parmesão, provolone e gorgonzola." },
            new Produto { Id = 4, Nome = "Frango com catupiry", CategoriaId = 1, Descricao = "Frango desfiado com catupiry, sobre molho de tomate e mussarela." });
    }
}
