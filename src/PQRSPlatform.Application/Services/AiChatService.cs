using System.Text;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Interfaces;
using PQRSPlatform.Domain.Interfaces;

namespace PQRSPlatform.Application.Services;

public class AiChatService
{
    private readonly IKnowledgeArticleRepository _articleRepository;
    private readonly IAiService _aiService;
    private readonly ICurrentTenant _currentTenant;
    private readonly float _similarityThreshold;

    public AiChatService(
        IKnowledgeArticleRepository articleRepository,
        IAiService aiService,
        ICurrentTenant currentTenant)
    {
        _articleRepository = articleRepository;
        _aiService = aiService;
        _currentTenant = currentTenant;
        _similarityThreshold = float.TryParse(
            Environment.GetEnvironmentVariable("RAG_SIMILARITY_THRESHOLD"), out var t) ? t : 0.7f;
    }

    public async Task<ChatResponse> HandleMessageAsync(ChatRequest request)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var embedding = await _aiService.GenerateEmbeddingAsync(request.Message);
        var searchResults = await _articleRepository.SearchByEmbeddingAsync(embedding, tenantId, 5);

        var relevantResults = searchResults.Where(r => r.Similarity >= _similarityThreshold).ToList();

        var contextBuilder = new StringBuilder();
        foreach (var result in relevantResults)
        {
            contextBuilder.AppendLine($"Title: {result.Article.Title}");
            contextBuilder.AppendLine($"Content: {result.Article.Content}");
            contextBuilder.AppendLine("---");
        }

        var context = contextBuilder.ToString();
        var reply = await _aiService.GenerateRagResponseAsync(request.Message, context);

        return new ChatResponse
        {
            Reply = reply,
            HasContext = relevantResults.Count > 0
        };
    }
}