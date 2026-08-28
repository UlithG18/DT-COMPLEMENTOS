using Pgvector;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Interfaces;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Interfaces;

namespace PQRSPlatform.Application.Services;

public class KnowledgeBaseService
{
    private readonly IKnowledgeArticleRepository _articleRepository;
    private readonly IAiService _aiService;
    private readonly ICurrentTenant _currentTenant;

    public KnowledgeBaseService(
        IKnowledgeArticleRepository articleRepository,
        IAiService aiService,
        ICurrentTenant currentTenant)
    {
        _articleRepository = articleRepository;
        _aiService = aiService;
        _currentTenant = currentTenant;
    }

    public async Task<KnowledgeArticleResponse> CreateArticleAsync(CreateKnowledgeArticleRequest request)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var embedding = await _aiService.GenerateEmbeddingAsync($"{request.Title} {request.Content}");

        var article = new KnowledgeArticle
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = request.Title,
            Content = request.Content,
            Category = request.Category,
            Embedding = new Vector(embedding),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var created = await _articleRepository.CreateAsync(article);
        return MapToResponse(created);
    }

    public async Task<KnowledgeArticleResponse?> GetArticleByIdAsync(Guid id)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var article = await _articleRepository.GetByIdAsync(id, tenantId);
        return article is null ? null : MapToResponse(article);
    }

    public async Task<IEnumerable<KnowledgeArticleResponse>> GetAllArticlesAsync()
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var articles = await _articleRepository.GetAllAsync(tenantId);
        return articles.Select(MapToResponse);
    }

    public async Task<KnowledgeArticleResponse?> UpdateArticleAsync(Guid id, CreateKnowledgeArticleRequest request)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var article = await _articleRepository.GetByIdAsync(id, tenantId);
        if (article is null) return null;

        var embedding = await _aiService.GenerateEmbeddingAsync($"{request.Title} {request.Content}");

        article.Title = request.Title;
        article.Content = request.Content;
        article.Category = request.Category;
        article.Embedding = new Vector(embedding);
        article.UpdatedAt = DateTime.UtcNow;

        var updated = await _articleRepository.UpdateAsync(article);
        return MapToResponse(updated);
    }

    public async Task DeleteArticleAsync(Guid id)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        await _articleRepository.DeleteAsync(id, tenantId);
    }

    public async Task<SearchKnowledgeResponse> SearchAsync(SearchKnowledgeRequest request)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var embedding = await _aiService.GenerateEmbeddingAsync(request.Query);
        var results = await _articleRepository.SearchByEmbeddingAsync(embedding, tenantId, request.TopK);

        return new SearchKnowledgeResponse
        {
            Results = results.Select(r => new SearchKnowledgeResponseItem
            {
                Article = MapToResponse(r.Article),
                Similarity = r.Similarity
            }).ToList()
        };
    }

    private static KnowledgeArticleResponse MapToResponse(KnowledgeArticle article) => new()
    {
        Id = article.Id,
        Title = article.Title,
        Content = article.Content,
        Category = article.Category,
        CreatedAt = article.CreatedAt
    };
}
