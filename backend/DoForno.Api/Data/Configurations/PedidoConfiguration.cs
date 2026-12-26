using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("pedidos", tabela =>
        {
            tabela.HasCheckConstraint("CK_pedidos_ValorTotal", "`ValorTotal` > 0");
            tabela.HasCheckConstraint("CK_pedidos_Status",
                "`Status` IN ('NaFila', 'EmPreparo', 'Pronto', 'Entregue', 'Cancelado')");
        });
        builder.Property(p => p.Identificacao).HasMaxLength(35);
        builder.Property(p => p.Observacao).HasMaxLength(90);
        builder.Property(p => p.ValorTotal).HasPrecision(12, 2);
        builder.Property(p => p.HashConteudo).HasMaxLength(64);

        // IsConcurrencyToken: o UPDATE só vale se o status no banco ainda for o que foi lido.
        // Assim, duas pessoas não alteram o mesmo pedido ao mesmo tempo sem perceber.
        builder.Property(p => p.Status)
            .HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();

        // O banco garante que cada chave gere um único pedido, mesmo com envios simultâneos.
        builder.HasIndex(p => p.ChaveIdempotencia).IsUnique();
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.EntregueEmUtc);

        builder.HasMany(p => p.Itens).WithOne()
            .HasForeignKey(i => i.PedidoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Historico).WithOne()
            .HasForeignKey(h => h.PedidoId).OnDelete(DeleteBehavior.Cascade);
    }
}
