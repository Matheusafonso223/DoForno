using System.Threading.RateLimiting;
using DoForno.Api.Data;
using DoForno.Api.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Seguranca;

/// <summary>Configuração de login, cookies, CSRF e limite de tentativas.</summary>
public static class SegurancaExtensions
{
    public const string LimiteDeLogin = "login";
    public const string LimiteDoAssistente = "assistente";
    public static readonly TimeSpan DuracaoDaSessao = TimeSpan.FromHours(12);

    public static void AddSeguranca(this WebApplicationBuilder builder)
    {
        var desenvolvimento = builder.Environment.IsDevelopment();
        var services = builder.Services;

        // O prefixo __Host- faz o navegador exigir HTTPS. Em desenvolvimento o painel usa http://localhost.
        var prefixo = desenvolvimento ? "" : "__Host-";
        void Proteger(CookieBuilder cookie, string nome)
        {
            cookie.Name = prefixo + nome;
            cookie.Path = "/";
            cookie.HttpOnly = true; // O JavaScript não consegue ler o cookie.
            cookie.SameSite = SameSiteMode.Strict; // Outros sites não conseguem usá-lo.
            cookie.SecurePolicy = desenvolvimento ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        }

        services.AddIdentityCore<Usuario>(opcoes =>
            {
                opcoes.User.RequireUniqueEmail = true;

                // Senha longa protege mais que exigir símbolos.
                opcoes.Password.RequiredLength = 12;
                opcoes.Password.RequiredUniqueChars = 5;
                opcoes.Password.RequireDigit = false;
                opcoes.Password.RequireLowercase = false;
                opcoes.Password.RequireUppercase = false;
                opcoes.Password.RequireNonAlphanumeric = false;

                opcoes.Lockout.MaxFailedAccessAttempts = 5;
                opcoes.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddErrorDescriber<ErrosEmPortugues>()
            .AddSignInManager();

        // Hash PBKDF2 com HMAC-SHA512 e sal individual; mais repetições encarecem ataques.
        services.Configure<PasswordHasherOptions>(opcoes => opcoes.IterationCount = 210_000);

        // Trocar a senha ou o perfil derruba as sessões abertas em até 5 minutos.
        services.Configure<SecurityStampValidatorOptions>(
            opcoes => opcoes.ValidationInterval = TimeSpan.FromMinutes(5));

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(opcoes =>
        {
            Proteger(opcoes.Cookie, "DoForno.Sessao");
            opcoes.ExpireTimeSpan = DuracaoDaSessao;

            // Sem renovação: o painel consulta a API a cada 5 segundos e a sessão nunca acabaria.
            opcoes.SlidingExpiration = false;

            opcoes.Events.OnRedirectToLogin = contexto => Recusar(contexto, StatusCodes.Status401Unauthorized);
            opcoes.Events.OnRedirectToAccessDenied = contexto => Recusar(contexto, StatusCodes.Status403Forbidden);
        });

        // As chaves que cifram os cookies ficam no perfil do usuário do sistema, fora do projeto.
        services.AddDataProtection().SetApplicationName("DoForno");

        // Tudo exige administrador, exceto o que tiver [AllowAnonymous]. Assim, esquecer
        // de proteger um endpoint novo o deixa fechado, e não aberto.
        services.AddAuthorizationBuilder().SetFallbackPolicy(
            new AuthorizationPolicyBuilder().RequireRole(Perfis.Administrador).Build());

        services.AddAntiforgery(opcoes =>
        {
            opcoes.HeaderName = "X-CSRF-TOKEN";
            Proteger(opcoes.Cookie, "DoForno.Csrf");
        });

        var tentativas = builder.Configuration.GetValue("Login:TentativasPorMinuto", 10);
        var mensagens = builder.Configuration.GetValue("Assistente:MensagensPorMinuto", 30);
        services.AddRateLimiter(opcoes =>
        {
            opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opcoes.OnRejected = (contexto, _) =>
            {
                contexto.HttpContext.Response.Headers.RetryAfter = "60";
                return ValueTask.CompletedTask;
            };
            LimitarPorMinuto(LimiteDeLogin, tentativas);
            LimitarPorMinuto(LimiteDoAssistente, mensagens);

            // Cada endereço tem sua própria contagem.
            void LimitarPorMinuto(string nome, int limite) =>
                opcoes.AddPolicy(nome, contexto => RateLimitPartition.GetFixedWindowLimiter(
                    contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limite,
                        Window = TimeSpan.FromMinutes(1)
                    }));
        });
    }

    /// <summary>Cabeçalhos que limitam o que o navegador aceita fazer com as páginas.</summary>
    public static void UseCabecalhosDeSeguranca(this WebApplication app) =>
        app.Use((contexto, proximo) =>
        {
            var cabecalhos = contexto.Response.Headers;
            cabecalhos.ContentSecurityPolicy =
                "default-src 'self'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'";
            cabecalhos.XContentTypeOptions = "nosniff";
            cabecalhos["Referrer-Policy"] = "no-referrer";
            return proximo(contexto);
        });

    /// <summary>
    /// Recusa qualquer alteração na API sem um token CSRF válido. A exceção é o endpoint marcado com
    /// [IgnoreAntiforgeryToken]: use só no que não altera dados nem depende da sessão.
    /// </summary>
    public static void UseProtecaoCsrf(this WebApplication app) =>
        app.Use(async (contexto, proximo) =>
        {
            var metodo = contexto.Request.Method;
            var somenteLeitura = HttpMethods.IsGet(metodo) || HttpMethods.IsHead(metodo) || HttpMethods.IsOptions(metodo);

            var dispensado = contexto.GetEndpoint()?.Metadata.GetMetadata<IgnoreAntiforgeryTokenAttribute>() is not null;

            if (contexto.Request.Path.StartsWithSegments("/api") && !somenteLeitura && !dispensado)
            {
                var antiforgery = contexto.RequestServices.GetRequiredService<IAntiforgery>();
                if (!await antiforgery.IsRequestValidAsync(contexto))
                {
                    await Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Token de segurança ausente ou vencido. Recarregue a página.",
                        extensions: new Dictionary<string, object?> { ["codigo"] = "csrf" })
                        .ExecuteAsync(contexto);
                    return;
                }
            }

            await proximo(contexto);
        });

    // Na API, responde o código de erro. Nas páginas sem sessão, leva à tela de login.
    private static Task Recusar(RedirectContext<CookieAuthenticationOptions> contexto, int status)
    {
        if (status == StatusCodes.Status401Unauthorized && !contexto.Request.Path.StartsWithSegments("/api"))
            contexto.Response.Redirect("/login.html");
        else
            contexto.Response.StatusCode = status;

        return Task.CompletedTask;
    }
}
