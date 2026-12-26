namespace DoForno.Api.Models;

/// <summary>Tamanho de pizza. Exemplo: Grande, com 8 fatias.</summary>
public class Tamanho
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public int Fatias { get; set; }

    /// <summary>Posição na lista, da menor para a maior.</summary>
    public int Ordem { get; set; }
    public bool Ativo { get; set; } = true;
}
