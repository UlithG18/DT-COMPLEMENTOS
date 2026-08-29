using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Models;

namespace PQRSPlatform.Tests;

public class AiChatServiceTests
{
    private readonly FakeArticleRepository _articles;
    private readonly FakeAiService _ai;
    private readonly FakeCurrentTenant _currentTenant;
    private readonly AiChatService _service;

    public AiChatServiceTests()
    {
        _articles = new FakeArticleRepository();
        _ai = new FakeAiService();
        _currentTenant = new FakeCurrentTenant { TenantId = TestTenantIds.TenantA };
        _service = new AiChatService(_articles, _ai, _currentTenant);
    }

    private static KnowledgeArticle Article(Guid tenantId, string title) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Title = title,
        Content = "Some useful content"
    };

    [Fact]
    public async Task HandleMessageAsync_WithRelevantResults_ReturnsContextAndReply()
    {
        var article = Article(TestTenantIds.TenantA, "How to reset password");
        _articles.SearchResults =
        [
            new SearchResult { Article = article, Similarity = 0.96f }
        ];

        var result = await _service.HandleMessageAsync(new ChatRequest { Message = "How do I reset my password?" });

        Assert.True(result.HasContext);
        Assert.Equal("RAG answer", result.Reply);
    }

    [Fact]
    public async Task HandleMessageAsync_WithIrrelevantResults_ReturnsNoContext()
    {
        var article = Article(TestTenantIds.TenantA, "Unrelated topic");
        _articles.SearchResults =
        [
            new SearchResult { Article = article, Similarity = 0.2f }
        ];

        var result = await _service.HandleMessageAsync(new ChatRequest { Message = "How do I reset my password?" });

        Assert.False(result.HasContext);
    }

    [Fact]
    public async Task HandleMessageAsync_IsolatesResultsByTenant()
    {
        var tenantBArticle = Article(TestTenantIds.TenantB, "Other tenant content");
        _articles.SearchResults =
        [
            new SearchResult { Article = tenantBArticle, Similarity = 0.99f }
        ];

        var result = await _service.HandleMessageAsync(new ChatRequest { Message = "Anything relevant?" });

        Assert.False(result.HasContext);
    }

    [Fact]
    public async Task HandleMessageAsync_RespectsCustomSimilarityThreshold()
    {
        try
        {
            Environment.SetEnvironmentVariable("RAG_SIMILARITY_THRESHOLD", "0.7");
            var article = Article(TestTenantIds.TenantA, "How to reset password");
            _articles.SearchResults =
            [
                new SearchResult { Article = article, Similarity = 0.65f }
            ];

            var result = await _service.HandleMessageAsync(new ChatRequest { Message = "How do I reset my password?" });

            Assert.False(result.HasContext);
        }
        finally
        {
            Environment.SetEnvironmentVariable("RAG_SIMILARITY_THRESHOLD", null);
        }
    }

    [Fact]
    public async Task HandleMessageAsync_WithoutTenantContext_Throws()
    {
        _currentTenant.TenantId = null;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.HandleMessageAsync(new ChatRequest { Message = "Hello" }));
    }
}