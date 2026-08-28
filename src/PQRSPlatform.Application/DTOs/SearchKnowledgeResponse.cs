namespace PQRSPlatform.Application.DTOs;

public record SearchKnowledgeResponseItem
{
    public KnowledgeArticleResponse Article { get; init; } = null!;
    public float Similarity { get; init; }
}

public record SearchKnowledgeResponse
{
    public List<SearchKnowledgeResponseItem> Results { get; init; } = new();
}
