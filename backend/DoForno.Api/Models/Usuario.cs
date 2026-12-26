using Microsoft.AspNetCore.Identity;

namespace DoForno.Api.Models;

/// <summary>Pessoa da equipe com acesso ao painel. O Identity guarda somente o hash da senha.</summary>
public class Usuario : IdentityUser<int>;

/// <summary>Perfis de acesso.</summary>
public static class Perfis
{
    public const string Administrador = "Administrador";
}
