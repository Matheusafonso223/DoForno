using System.ComponentModel.DataAnnotations;
using DoForno.Api.DTOs;
using DoForno.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoForno.Api.Controllers;

[ApiController]
[Route("api/produtos")]
public class ProdutosController(ProdutoService produtoService) : ControllerBase
{
    /// <summary>Lista os produtos disponíveis no cardápio, com os preços por tamanho.</summary>
    /// <param name="categoriaId">Opcional. Mostra somente os produtos desta categoria.</param>
    /// <param name="incluirIndisponiveis">Opcional. Traz também os produtos sem preço à venda, com a lista de preços vazia.</param>
    /// <response code="200">Produtos encontrados. A lista pode estar vazia.</response>
    /// <response code="400">O filtro informado é inválido.</response>
    /// <response code="503">O banco de dados está indisponível.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<ProdutoResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<ProdutoResponse>>> Listar(
        [FromQuery, Range(1, int.MaxValue, ErrorMessage = "A categoria deve ser um número maior que zero.")]
        int? categoriaId,
        [FromQuery] bool incluirIndisponiveis,
        CancellationToken cancellationToken)
    {
        return Ok(await produtoService.ListarAsync(categoriaId, incluirIndisponiveis, cancellationToken));
    }
}
