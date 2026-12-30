using DoForno.Api.Administracao;
using DoForno.Api.Data;
using DoForno.Api.Errors;
using DoForno.Api.Seguranca;
using DoForno.Api.Services;
using DoForno.Api.Services.Assistente;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

// Publicada, a aplicação leva o frontend ao lado do executável e pode ser iniciada de qualquer pasta.
// Em desenvolvimento, ele é lido direto da pasta frontend do repositório.
var frontendPublicado = Path.Combine(AppContext.BaseDirectory, "frontend");
var publicada = Directory.Exists(frontendPublicado);

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = publicada ? AppContext.BaseDirectory : null
});

// 1. Serviços: o que a aplicação tem disponível para usar.
builder.Services.AddControllers();
builder.Services.AddOpenApi(opcoes =>
{
    var seguranca = new OpenApiSeguranca("DoForno.Sessao");
    opcoes.AddDocumentTransformer(seguranca);
    opcoes.AddOperationTransformer(seguranca);
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddScoped<PromocaoService>();
builder.Services.AddScoped<ProdutoService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<IndicadorService>();
builder.Services.AddScoped<PainelService>();
builder.Services.AddScoped<AuthService>();

// Xau, o assistente do cardápio. Uma futura IA entra trocando o IInterpretador.
builder.Services.AddScoped<LeitorDeCardapio>();
builder.Services.AddSingleton<IInterpretador, InterpretadorPorRegras>();
builder.Services.AddSingleton(Random.Shared);
builder.Services.AddSingleton<Recomendador>();
builder.Services.AddSingleton<Redator>();
builder.Services.AddScoped<AssistenteService>();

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

// Reduz HTML, CSS, JavaScript e SVG do cardápio. Só ele usa: são arquivos públicos, sem segredos,
// e por isso comprimir também em HTTPS não abre brecha.
builder.Services.AddResponseCompression(opcoes =>
{
    opcoes.EnableForHttps = true;
    opcoes.MimeTypes = ["text/html", "text/css", "text/javascript", "image/svg+xml"];
});

builder.AddSeguranca();

var app = builder.Build();

// "dotnet run -- criar-admin" cria uma conta e termina, sem iniciar o servidor.
if (args is [CriarAdministrador.Comando])
{
    return await CriarAdministrador.ExecutarAsync(app.Services);
}

// 2. Pipeline: o caminho que cada requisição percorre. A ordem importa.
app.UseExceptionHandler(); // Erros não previstos viram uma resposta padronizada.
app.UseStatusCodePages(); // Respostas como 404 também seguem o mesmo formato.
app.UseCabecalhosDeSeguranca();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts(); // O navegador passa a usar somente HTTPS.
    app.UseHttpsRedirection();
}

var frontend = new PhysicalFileProvider(publicada
    ? frontendPublicado
    : Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "frontend")));

// Arquivos liberados sem login. Qualquer outro arquivo do frontend exige sessão.
string[] publicos = ["/login.html", "/login.js", "/api.js", "/style.css"];
app.UseWhen(
    contexto => publicos.Contains(contexto.Request.Path.Value, StringComparer.OrdinalIgnoreCase),
    ramo => ramo.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = frontend,
        // O navegador confere se há versão nova antes de usar a cópia guardada.
        OnPrepareResponse = arquivo => arquivo.Context.Response.Headers.CacheControl = "no-cache"
    }));

// Área do cliente, em /cardapio. É pública e termina aqui: o que não existir nela responde 404,
// sem passar pelo login nem alcançar os arquivos do painel.
var cardapio = new PhysicalFileProvider(Path.Combine(frontend.Root, "cardapio"));
app.MapWhen(contexto => contexto.Request.Path.StartsWithSegments("/cardapio"), ramo =>
{
    ramo.UseResponseCompression();
    ramo.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = cardapio,
        RequestPath = "/cardapio",
        RedirectToAppendTrailingSlash = false // Mantém o endereço como /cardapio.
    });
    ramo.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = cardapio,
        RequestPath = "/cardapio",
        OnPrepareResponse = arquivo => arquivo.Context.Response.Headers.CacheControl = "no-cache"
    });
});

app.UseRateLimiter();
app.UseAuthentication(); // Quem é? Lê o cookie de sessão.
app.UseAuthorization(); // Pode? Barra quem não é administrador.
app.UseProtecaoCsrf();

app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontend }); // "/" abre o index.html.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = frontend,
    // Não guarda cópia do painel: depois de sair, o botão Voltar não o mostra.
    OnPrepareResponse = arquivo => arquivo.Context.Response.Headers.CacheControl = "no-store"
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous(); // GET /openapi/v1.json
}

app.MapControllers();

app.Run();
return 0;
