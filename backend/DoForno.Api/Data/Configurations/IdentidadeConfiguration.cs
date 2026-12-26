using DoForno.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Data.Configurations;

/// <summary>Nomes das tabelas do ASP.NET Core Identity, no padrão do projeto.</summary>
public static class IdentidadeConfiguration
{
    public static void ConfigurarIdentidade(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(usuario =>
        {
            usuario.ToTable("usuarios");

            // Fim do bloqueio por tentativas, gravado sempre em UTC.
            usuario.Property(u => u.LockoutEnd).HasConversion(
                valor => valor!.Value.UtcDateTime,
                valor => new DateTimeOffset(DateTime.SpecifyKind(valor, DateTimeKind.Utc)));
        });

        modelBuilder.Entity<IdentityRole<int>>(perfil =>
        {
            perfil.ToTable("perfis");
            perfil.HasData(new IdentityRole<int>
            {
                Id = 1,
                Name = Perfis.Administrador,
                NormalizedName = Perfis.Administrador.ToUpperInvariant(),
                ConcurrencyStamp = "b9a5f3e2-6c1d-4f0a-9d57-2f8f4c1e7a10"
            });
        });

        modelBuilder.Entity<IdentityUserRole<int>>().ToTable("usuario_perfis");
        modelBuilder.Entity<IdentityUserClaim<int>>().ToTable("usuario_claims");
        modelBuilder.Entity<IdentityUserLogin<int>>().ToTable("usuario_logins");
        modelBuilder.Entity<IdentityUserToken<int>>().ToTable("usuario_tokens");
        modelBuilder.Entity<IdentityRoleClaim<int>>().ToTable("perfil_claims");
    }
}
