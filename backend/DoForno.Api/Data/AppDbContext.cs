using Microsoft.EntityFrameworkCore;

namespace DoForno.Api.Data;

/// <summary>
/// Representa a conexão com o banco no Entity Framework Core.
/// As tabelas (DbSet) serão adicionadas junto com os Models.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
