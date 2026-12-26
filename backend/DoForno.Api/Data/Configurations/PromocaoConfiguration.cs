using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class PromocaoConfiguration : IEntityTypeConfiguration<Promocao>
{
    public void Configure(EntityTypeBuilder<Promocao> builder)
    {
        builder.ToTable("promocoes", tabela =>
        {
            tabela.HasCheckConstraint("CK_promocoes_Desconto",
                "`Desconto` > 0 AND (`TipoDesconto` <> 'Percentual' OR `Desconto` <= 100)");
            tabela.HasCheckConstraint("CK_promocoes_TipoDesconto",
                "`TipoDesconto` IN ('Percentual', 'ValorFixo')");
            tabela.HasCheckConstraint("CK_promocoes_Periodo", "`FimUtc` > `InicioUtc`");
        });
        builder.Property(p => p.Nome).HasMaxLength(80);
        builder.Property(p => p.Descricao).HasMaxLength(300);
        builder.Property(p => p.Desconto).HasPrecision(10, 2);

        // Grava o nome do tipo no banco, mais legível que um número.
        builder.Property(p => p.TipoDesconto).HasConversion<string>().HasMaxLength(20);

        builder.HasMany(p => p.Produtos)
            .WithMany(p => p.Promocoes)
            .UsingEntity(
                "promocao_produtos",
                direita => direita.HasOne(typeof(Produto)).WithMany()
                    .HasForeignKey("ProdutoId").OnDelete(DeleteBehavior.Cascade),
                esquerda => esquerda.HasOne(typeof(Promocao)).WithMany()
                    .HasForeignKey("PromocaoId").OnDelete(DeleteBehavior.Cascade),
                ligacao => ligacao.HasKey("PromocaoId", "ProdutoId"));
    }
}
