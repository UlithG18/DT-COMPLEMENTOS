namespace PQRSPlatform.Application.DTOs;

public record KnowledgeArticleResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}
