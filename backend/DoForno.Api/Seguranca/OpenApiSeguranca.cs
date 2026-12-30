using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace DoForno.Api.Seguranca;

/// <summary>Mostra no OpenAPI quais endpoints exigem login e quais pedem o token CSRF.</summary>
public class OpenApiSeguranca(string nomeDoCookie) : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    private const string Esquema = "sessao";

    public Task TransformAsync(
        OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[Esquema] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = nomeDoCookie,
            Description = "Cookie HttpOnly recebido em POST /api/auth/login."
        };
        return Task.CompletedTask;
    }

    public Task TransformAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        operation.Responses ??= [];

        if (!context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security = [new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(Esquema, context.Document)] = []
            }];
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Sem sessão, ou sessão vencida." });
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "A conta não é de administrador." });
        }

        if (context.Description.HttpMethod is not "GET"
            && !context.Description.ActionDescriptor.EndpointMetadata.OfType<IgnoreAntiforgeryTokenAttribute>().Any())
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-CSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Token obtido em GET /api/auth/sessao.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }

        return Task.CompletedTask;
    }
}
