using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class TamanhoConfiguration : IEntityTypeConfiguration<Tamanho>
{
    public void Configure(EntityTypeBuilder<Tamanho> builder)
    {
        builder.ToTable("tamanhos", tabela =>
            tabela.HasCheckConstraint("CK_tamanhos_Fatias", "`Fatias` > 0"));
        builder.Property(t => t.Nome).HasMaxLength(40);
        builder.HasIndex(t => t.Nome).IsUnique();
    }
}
