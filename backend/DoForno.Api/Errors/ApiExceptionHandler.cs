using System.Data.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Errors;

/// <summary>
/// Transforma as exceções da API em respostas padronizadas. Regras de negócio mostram a
/// própria mensagem; nos erros técnicos, o detalhe vai só para o log.
/// </summary>
public class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, titulo) = exception switch
        {
            RegraDeNegocioException => (StatusCodes.Status422UnprocessableEntity, exception.Message),
            ConflitoException => (StatusCodes.Status409Conflict, exception.Message),
            _ when VeioDoBanco(exception) => (StatusCodes.Status503ServiceUnavailable,
                "O banco de dados está indisponível. Tente novamente em instantes."),
            _ => (StatusCodes.Status500InternalServerError, "Ocorreu um erro interno.")
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Erro ao processar {Metodo} {Caminho}",
                httpContext.Request.Method, httpContext.Request.Path);
        }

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
