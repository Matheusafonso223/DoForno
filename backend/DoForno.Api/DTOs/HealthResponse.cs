namespace DoForno.Api.DTOs;

/// <summary>Resposta do endpoint GET /api/health.</summary>
public record HealthResponse(string Status, string Servico, DateTimeOffset DataHora);
