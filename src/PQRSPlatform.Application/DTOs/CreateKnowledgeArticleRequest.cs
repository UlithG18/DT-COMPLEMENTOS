namespace PQRSPlatform.Application.DTOs;

public record CreateKnowledgeArticleRequest
{
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
}
