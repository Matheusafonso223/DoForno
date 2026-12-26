using DoForno.Api.Data;
using DoForno.Api.Errors;
using DoForno.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// 1. Serviços: o que a aplicação tem disponível para usar.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddScoped<ProdutoService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<IndicadorService>();
builder.Services.AddScoped<PainelService>();
builder.Services.AddSingleton(TimeProvider.System); // Relógio trocável nos testes.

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
app.UseExceptionHandler(); // Erros não previstos viram uma resposta padronizada.
app.UseStatusCodePages(); // Respostas como 404 também seguem o mesmo formato.

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // GET /openapi/v1.json
}
else
{
    app.UseHttpsRedirection();
}

// Entrega o painel (HTML, CSS e JS) no mesmo endereço da API, o que dispensa CORS.
var frontend = new PhysicalFileProvider(
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "frontend")));
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontend }); // "/" abre o index.html.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = frontend,
    // O navegador confere se há versão nova antes de usar a cópia guardada.
    OnPrepareResponse = contexto => contexto.Context.Response.Headers.CacheControl = "no-cache"
});

app.MapControllers();

app.Run();
