using System.ComponentModel.DataAnnotations;

namespace DoForno.Api.DTOs;

/// <summary>Dados de acesso ao painel.</summary>
public class LoginRequest
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(256, ErrorMessage = "O e-mail deve ter até 256 caracteres.")]
    public string Email { get; init; } = "";

    // O limite evita que senhas gigantes ocupem o servidor calculando o hash.
    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(128, ErrorMessage = "A senha deve ter até 128 caracteres.")]
    public string Senha { get; init; } = "";
}

/// <summary>Situação da sessão neste navegador.</summary>
/// <param name="Autenticado">Indica se há uma sessão válida.</param>
/// <param name="Email">E-mail de quem entrou, ou null.</param>
/// <param name="TokenCsrf">Valor a enviar no cabeçalho X-CSRF-TOKEN. Muda depois do login.</param>
public record SessaoResponse(bool Autenticado, string? Email, string TokenCsrf);
