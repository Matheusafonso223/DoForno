using DoForno.Api.Data;
using DoForno.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace DoForno.Api.Administracao;

/// <summary>
/// Comando "criar-admin", executado no terminal do servidor. É a única forma de criar contas:
/// exige acesso à máquina e à conexão do banco, e nenhum endpoint faz o mesmo.
/// </summary>
public static class CriarAdministrador
{
    public const string Comando = "criar-admin";

    public static async Task<int> ExecutarAsync(IServiceProvider services)
    {
        Console.Write("E-mail do administrador: ");
        var email = Console.ReadLine()?.Trim() ?? "";
        var senha = LerSenha("Senha (mínimo de 12 caracteres): ");
        if (senha != LerSenha("Repita a senha: "))
        {
            Console.Error.WriteLine("As senhas não são iguais. Nada foi gravado.");
            return 1;
        }

        await using var escopo = services.CreateAsyncScope();
        var erros = await CriarAsync(escopo.ServiceProvider, email, senha);
        foreach (var erro in erros) Console.Error.WriteLine(erro);
        if (erros.Count > 0)
        {
            Console.Error.WriteLine("Nada foi gravado.");
            return 1;
        }

        Console.WriteLine("Administrador criado.");
        return 0;
    }

    /// <summary>Cria a conta e devolve os erros. Lista vazia significa sucesso.</summary>
    public static async Task<IReadOnlyList<string>> CriarAsync(IServiceProvider services, string email, string senha)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var usuarios = services.GetRequiredService<UserManager<Usuario>>();

        // Transação: ou grava a conta com o perfil, ou não grava nada.
        await using var transacao = await db.Database.BeginTransactionAsync();
        var usuario = new Usuario { UserName = email, Email = email };

        var resultado = await usuarios.CreateAsync(usuario, senha);
        if (resultado.Succeeded) resultado = await usuarios.AddToRoleAsync(usuario, Perfis.Administrador);
        if (!resultado.Succeeded) return [.. resultado.Errors.Select(e => e.Description).Distinct()];

        await transacao.CommitAsync();
        return [];
    }

    // A senha não aparece na tela nem é aceita como argumento, que ficaria no histórico do terminal.
    private static string LerSenha(string pergunta)
    {
        Console.Write(pergunta);
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";

        var senha = new System.Text.StringBuilder();
        while (Console.ReadKey(intercept: true) is var tecla && tecla.Key != ConsoleKey.Enter)
        {
            if (tecla.Key == ConsoleKey.Backspace) senha.Length = Math.Max(0, senha.Length - 1);
            else if (!char.IsControl(tecla.KeyChar)) senha.Append(tecla.KeyChar);
        }

        Console.WriteLine();
        return senha.ToString();
    }
}
