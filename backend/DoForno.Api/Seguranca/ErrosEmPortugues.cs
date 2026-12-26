using Microsoft.AspNetCore.Identity;

namespace DoForno.Api.Seguranca;

/// <summary>Mensagens do Identity que aparecem ao criar um administrador.</summary>
public class ErrosEmPortugues : IdentityErrorDescriber
{
    public override IdentityError PasswordTooShort(int length) =>
        Erro(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Erro(nameof(PasswordRequiresUniqueChars), $"A senha deve ter pelo menos {uniqueChars} caracteres diferentes.");

    public override IdentityError InvalidEmail(string? email) =>
        Erro(nameof(InvalidEmail), "O e-mail é inválido.");

    public override IdentityError InvalidUserName(string? userName) =>
        Erro(nameof(InvalidUserName), "O e-mail tem caracteres não permitidos.");

    public override IdentityError DuplicateEmail(string email) =>
        Erro(nameof(DuplicateEmail), "Já existe um usuário com este e-mail.");

    public override IdentityError DuplicateUserName(string userName) =>
        Erro(nameof(DuplicateUserName), "Já existe um usuário com este e-mail.");

    private static IdentityError Erro(string codigo, string descricao) =>
        new() { Code = codigo, Description = descricao };
}
