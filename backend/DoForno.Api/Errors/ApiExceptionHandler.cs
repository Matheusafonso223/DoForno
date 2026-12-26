using System.Data.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Errors;

/// <summary>
/// Trata os erros não previstos de toda a API. O detalhe técnico vai para o log;
/// o cliente recebe somente uma mensagem genérica.
/// </summary>
public class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Erro ao processar {Metodo} {Caminho}",
            httpContext.Request.Method, httpContext.Request.Path);

        var (status, titulo) = VeioDoBanco(exception)
            ? (StatusCodes.Status503ServiceUnavailable, "O banco de dados está indisponível. Tente novamente em instantes.")
            : (StatusCodes.Status500InternalServerError, "Ocorreu um erro interno.");

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Title = titulo }
        });
    }

    // O EF pode embrulhar o erro do MySQL em outra exceção, por isso a busca nas internas.
    private static bool VeioDoBanco(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            if (exception is DbException) return true;
        }

        return false;
    }
}
