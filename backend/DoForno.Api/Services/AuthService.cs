using DoForno.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace DoForno.Api.Services;

/// <summary>Entrada e saída do painel.</summary>
public class AuthService(
    UserManager<Usuario> usuarios,
    SignInManager<Usuario> acesso,
    IPasswordHasher<Usuario> hasher,
    ILogger<AuthService> logger)
{
    private static string? _hashFicticio;

    /// <summary>
    /// Confere a senha e cria o cookie. O retorno não diz o motivo da recusa: revelar que
    /// o e-mail existe, ou que está bloqueado, ajudaria um invasor.
    /// </summary>
    public async Task<bool> EntrarAsync(string email, string senha)
    {
        var usuario = await usuarios.FindByEmailAsync(email);

        if (usuario is null || await usuarios.IsLockedOutAsync(usuario))
        {
            // Gasta o mesmo tempo de uma conferência real, para a demora também não revelar nada.
            _hashFicticio ??= hasher.HashPassword(new Usuario(), Guid.NewGuid().ToString());
            hasher.VerifyHashedPassword(new Usuario(), _hashFicticio, senha);
            logger.LogWarning("Login recusado: conta inexistente ou bloqueada.");
            return false;
        }

        var resultado = await acesso.CheckPasswordSignInAsync(usuario, senha, lockoutOnFailure: true);
        if (!resultado.Succeeded)
        {
            logger.LogWarning("Login recusado para o usuário {Id}. Bloqueado: {Bloqueado}",
                usuario.Id, resultado.IsLockedOut);
            return false;
        }

        // isPersistent: false faz o cookie sumir quando o navegador é fechado.
        await acesso.SignInAsync(usuario, isPersistent: false);
        logger.LogInformation("Login do usuário {Id}.", usuario.Id);
        return true;
    }

    public Task SairAsync() => acesso.SignOutAsync();
}
