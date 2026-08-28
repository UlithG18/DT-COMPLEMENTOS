namespace PQRSPlatform.Application.DTOs;

public record SearchKnowledgeRequest
{
    public string Query { get; init; } = string.Empty;
    public int TopK { get; init; } = 5;
}
