namespace DoForno.Api.Models;

/// <summary>Desconto por período, válido para os produtos associados em todos os tamanhos.</summary>
public class Promocao
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public string? Descricao { get; set; }

    public TipoDesconto TipoDesconto { get; set; }
    public decimal Desconto { get; set; }

    // Datas gravadas em UTC; a conversão para o horário de Brasília é feita na exibição.
    public DateTime InicioUtc { get; set; }
    public DateTime FimUtc { get; set; }
    public bool Ativa { get; set; } = true;

    public List<Produto> Produtos { get; } = [];
}
