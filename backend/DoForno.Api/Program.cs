using DoForno.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Serviços: o que a aplicação tem disponível para usar.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// A conexão só é lida quando algum código pede o AppDbContext.
// Por isso a API funciona mesmo antes de o banco ser configurado.
builder.Services.AddDbContext<AppDbContext>(opcoes =>
{
    var conexao = builder.Configuration.GetConnectionString("DoForno")
        ?? throw new InvalidOperationException(
            "Configure a conexão 'ConnectionStrings:DoForno' com dotnet user-secrets.");

    opcoes.UseMySQL(conexao);
});

var app = builder.Build();

// 2. Pipeline: o caminho que cada requisição percorre.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // GET /openapi/v1.json
}
else
{
    app.UseHttpsRedirection();
}

app.MapControllers();

app.Run();
