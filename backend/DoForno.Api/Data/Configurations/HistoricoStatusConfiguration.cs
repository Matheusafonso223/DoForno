using DoForno.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoForno.Api.Data.Configurations;

public class HistoricoStatusConfiguration : IEntityTypeConfiguration<HistoricoStatus>
{
    public void Configure(EntityTypeBuilder<HistoricoStatus> builder)
    {
        builder.ToTable("historico_status");
        builder.Property(h => h.StatusAnterior).HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.StatusNovo).HasConversion<string>().HasMaxLength(20);
    }
}
