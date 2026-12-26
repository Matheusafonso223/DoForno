using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class ItemPedidoConfiguration : IEntityTypeConfiguration<ItemPedido>
{
    public void Configure(EntityTypeBuilder<ItemPedido> builder)
    {
        builder.ToTable("itens_pedido", tabela =>
        {
            tabela.HasCheckConstraint("CK_itens_pedido_Quantidade", "`Quantidade` BETWEEN 1 AND 20");
            tabela.HasCheckConstraint("CK_itens_pedido_PrecoUnitario", "`PrecoUnitario` > 0");
        });
        builder.Property(i => i.NomeProduto).HasMaxLength(80);
        builder.Property(i => i.NomeTamanho).HasMaxLength(40);
        builder.Property(i => i.PrecoUnitario).HasPrecision(10, 2);
        builder.HasIndex(i => new { i.PedidoId, i.ProdutoId, i.TamanhoId }).IsUnique();

        // Produto ou tamanho já vendido não pode ser excluído, apenas desativado.
        builder.HasOne<Produto>().WithMany()
            .HasForeignKey(i => i.ProdutoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tamanho>().WithMany()
            .HasForeignKey(i => i.TamanhoId).OnDelete(DeleteBehavior.Restrict);
    }
}
