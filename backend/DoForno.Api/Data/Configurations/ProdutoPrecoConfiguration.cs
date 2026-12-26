using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class ProdutoPrecoConfiguration : IEntityTypeConfiguration<ProdutoPreco>
{
    public void Configure(EntityTypeBuilder<ProdutoPreco> builder)
    {
        builder.ToTable("produto_precos", tabela =>
            tabela.HasCheckConstraint("CK_produto_precos_Valor", "`Valor` > 0"));

        // Chave composta: cada produto tem um único preço por tamanho.
        builder.HasKey(p => new { p.ProdutoId, p.TamanhoId });
        builder.Property(p => p.Valor).HasPrecision(10, 2);

        builder.HasOne(p => p.Produto)
            .WithMany(p => p.Precos)
            .HasForeignKey(p => p.ProdutoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Tamanho)
            .WithMany()
            .HasForeignKey(p => p.TamanhoId)
            .OnDelete(DeleteBehavior.Restrict);

        // Preços do tamanho Grande, iguais aos do painel.
        builder.HasData(
            new ProdutoPreco { ProdutoId = 1, TamanhoId = 1, Valor = 40m },
            new ProdutoPreco { ProdutoId = 2, TamanhoId = 1, Valor = 45m },
            new ProdutoPreco { ProdutoId = 3, TamanhoId = 1, Valor = 50m },
            new ProdutoPreco { ProdutoId = 4, TamanhoId = 1, Valor = 48m });
    }
}
