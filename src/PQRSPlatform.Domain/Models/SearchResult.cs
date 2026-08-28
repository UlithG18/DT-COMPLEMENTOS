using PQRSPlatform.Domain.Entities;

namespace PQRSPlatform.Domain.Models;

public record SearchResult
{
    public KnowledgeArticle Article { get; init; } = null!;
    public float Similarity { get; init; }
}
