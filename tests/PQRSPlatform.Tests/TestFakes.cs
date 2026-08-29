using PQRSPlatform.Application.Interfaces;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Domain.Models;

namespace PQRSPlatform.Tests;

internal static class TestTenantIds
{
    public static readonly Guid TenantA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid TenantB = Guid.Parse("22222222-2222-2222-2222-222222222222");
}

internal sealed class FakeCurrentTenant : ICurrentTenant
{
    public Guid? TenantId { get; set; }
}

internal sealed class FakeTokenService : ITokenService
{
    public string GeneratedToken { get; set; } = "token";
    public string GenerateToken(User user) => GeneratedToken;
}

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<User?> GetByIdAsync(Guid id, Guid tenantId) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id && u.TenantId == tenantId));

    public Task<User?> GetByEmailAsync(string email, Guid tenantId) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Email == email && u.TenantId == tenantId));

    public Task<User> CreateAsync(User user)
    {
        Users.Add(user);
        return Task.FromResult(user);
    }

    public Task<User> UpdateAsync(User user)
    {
        var index = Users.FindIndex(u => u.Id == user.Id);
        if (index >= 0) Users[index] = user;
        return Task.FromResult(user);
    }
}

internal sealed class FakeArticleRepository : IKnowledgeArticleRepository
{
    public List<KnowledgeArticle> Articles { get; } = [];
    public List<SearchResult> SearchResults { get; set; } = [];

    public Task<KnowledgeArticle?> GetByIdAsync(Guid id, Guid tenantId) =>
        Task.FromResult(Articles.FirstOrDefault(a => a.Id == id && a.TenantId == tenantId));

    public Task<IEnumerable<KnowledgeArticle>> GetAllAsync(Guid tenantId) =>
        Task.FromResult<IEnumerable<KnowledgeArticle>>(Articles.Where(a => a.TenantId == tenantId));

    public Task<KnowledgeArticle> CreateAsync(KnowledgeArticle article)
    {
        Articles.Add(article);
        return Task.FromResult(article);
    }

    public Task<KnowledgeArticle> UpdateAsync(KnowledgeArticle article) => Task.FromResult(article);

    public Task DeleteAsync(Guid id, Guid tenantId)
    {
        Articles.RemoveAll(a => a.Id == id && a.TenantId == tenantId);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<SearchResult>> SearchByEmbeddingAsync(float[] embedding, Guid tenantId, int topK) =>
        Task.FromResult<IEnumerable<SearchResult>>(SearchResults.Where(r => r.Article.TenantId == tenantId).Take(topK));
}

internal sealed class FakeAiService : IAiService
{
    public Func<string, Task<float[]>> OnEmbed { get; set; } = _ => Task.FromResult(Array.Empty<float>());
    public Func<string, Task<TicketClassification>> OnClassify { get; set; } =
        _ => Task.FromResult(new TicketClassification { Type = TicketType.Question, Priority = TicketPriority.Low, Sentiment = Sentiment.Positive, Summary = "sum" });
    public Func<string, string, Task<string>> OnRag { get; set; } = (_, _) => Task.FromResult("RAG answer");
    public bool ThrowOnClassify { get; set; }

    public Task<float[]> GenerateEmbeddingAsync(string text) => OnEmbed(text);

    public Task<TicketClassification> ClassifyTicketAsync(string description)
    {
        if (ThrowOnClassify) throw new IOException("provider down");
        return OnClassify(description);
    }

    public Task<IEnumerable<SearchResult>> SearchKnowledgeBaseAsync(float[] embedding, Guid tenantId, int topK) =>
        Task.FromResult<IEnumerable<SearchResult>>([]);

    public Task<string> GenerateRagResponseAsync(string userMessage, string knowledgeContext) =>
        OnRag(userMessage, knowledgeContext);
}

internal sealed class FakeTicketRepository : ITicketRepository
{
    public List<Ticket> Tickets { get; } = [];

    public Task<Ticket?> GetByIdAsync(Guid id, Guid tenantId) =>
        Task.FromResult(Tickets.FirstOrDefault(t => t.Id == id && t.TenantId == tenantId));

    public Task<IEnumerable<Ticket>> GetAllAsync(Guid tenantId, TicketStatus? status = null, TicketPriority? priority = null)
    {
        var query = Tickets.Where(t => t.TenantId == tenantId).AsEnumerable();
        if (status.HasValue) query = query.Where(t => t.Status == status.Value);
        if (priority.HasValue) query = query.Where(t => t.Priority == priority.Value);
        return Task.FromResult(query);
    }

    public Task<Ticket> CreateAsync(Ticket ticket)
    {
        Tickets.Add(ticket);
        return Task.FromResult(ticket);
    }

    public Task<Ticket> UpdateAsync(Ticket ticket)
    {
        var index = Tickets.FindIndex(t => t.Id == ticket.Id);
        if (index >= 0) Tickets[index] = ticket;
        return Task.FromResult(ticket);
    }

    public Task<IEnumerable<Ticket>> GetByStatusAsync(Guid tenantId, TicketStatus status) =>
        Task.FromResult<IEnumerable<Ticket>>(Tickets.Where(t => t.TenantId == tenantId && t.Status == status));
}

internal sealed class FakeDeflectionRepository : ITicketDeflectionRepository
{
    public List<TicketDeflection> Deflections { get; } = [];

    public Task CreateAsync(TicketDeflection deflection)
    {
        Deflections.Add(deflection);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<TicketDeflection>> GetAllAsync(Guid tenantId) =>
        Task.FromResult<IEnumerable<TicketDeflection>>(Deflections.Where(d => d.TenantId == tenantId));

    public Task<int> CountAsync(Guid tenantId) =>
        Task.FromResult(Deflections.Count(d => d.TenantId == tenantId));
}

internal sealed class FakeTenantRepository : ITenantRepository
{
    public List<Tenant> Tenants { get; } = [];

    public Task<Tenant?> GetByIdAsync(Guid id) =>
        Task.FromResult(Tenants.FirstOrDefault(t => t.Id == id));

    public Task<Tenant?> GetBySlugAsync(string slug) =>
        Task.FromResult(Tenants.FirstOrDefault(t => t.Slug == slug));

    public Task<Tenant?> GetByApiKeyAsync(string apiKey) =>
        Task.FromResult(Tenants.FirstOrDefault(t => t.ApiKey == apiKey && t.IsActive));

    public Task<Tenant?> GetByDomainAsync(string host) =>
        Task.FromResult(Tenants.FirstOrDefault(t => t.AllowedDomains.Contains(host) && t.IsActive));

    public Task<IEnumerable<Tenant>> GetAllAsync() =>
        Task.FromResult<IEnumerable<Tenant>>(Tenants);

    public Task<Tenant> CreateAsync(Tenant tenant)
    {
        Tenants.Add(tenant);
        return Task.FromResult(tenant);
    }

    public Task<Tenant> UpdateAsync(Tenant tenant) => Task.FromResult(tenant);
}