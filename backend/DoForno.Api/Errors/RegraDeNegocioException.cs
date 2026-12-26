namespace DoForno.Api.Errors;

/// <summary>Os dados têm formato válido, mas violam uma regra da pizzaria. Vira HTTP 422.</summary>
public class RegraDeNegocioException(string mensagem) : Exception(mensagem);

/// <summary>A operação não combina com a situação atual do pedido. Vira HTTP 409.</summary>
public class ConflitoException(string mensagem) : Exception(mensagem);
