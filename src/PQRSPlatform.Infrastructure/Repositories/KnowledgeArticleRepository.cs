using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Domain.Models;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.Infrastructure.Repositories;

public class KnowledgeArticleRepository : IKnowledgeArticleRepository
{
    private readonly AppDbContext _context;

    public KnowledgeArticleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<KnowledgeArticle?> GetByIdAsync(Guid id, Guid tenantId)
    {
        return await _context.KnowledgeArticles
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId);
    }

    public async Task<IEnumerable<KnowledgeArticle>> GetAllAsync(Guid tenantId)
    {
        return await _context.KnowledgeArticles
            .Where(a => a.TenantId == tenantId)
            .OrderBy(a => a.Title)
            .ToListAsync();
    }

    public async Task<KnowledgeArticle> CreateAsync(KnowledgeArticle article)
    {
        _context.KnowledgeArticles.Add(article);
        await _context.SaveChangesAsync();
        return article;
    }

    public async Task<KnowledgeArticle> UpdateAsync(KnowledgeArticle article)
    {
        _context.KnowledgeArticles.Update(article);
        await _context.SaveChangesAsync();
        return article;
    }

    public async Task DeleteAsync(Guid id, Guid tenantId)
    {
        var article = await _context.KnowledgeArticles
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId);

        if (article is not null)
        {
            _context.KnowledgeArticles.Remove(article);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<SearchResult>> SearchByEmbeddingAsync(float[] embedding, Guid tenantId, int topK)
    {
        var queryVector = new Vector(embedding);

        var results = await _context.KnowledgeArticles
            .Where(a => a.TenantId == tenantId)
            .Select(a => new SearchResult
            {
                Article = a,
                Similarity = (float)(1 - a.Embedding!.CosineDistance(queryVector))
            })
            .OrderByDescending(r => r.Similarity)
            .Take(topK)
            .ToListAsync();

        return results;
    }
}
