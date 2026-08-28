using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Models;

namespace PQRSPlatform.Domain.Interfaces;

public interface IKnowledgeArticleRepository
{
    Task<KnowledgeArticle?> GetByIdAsync(Guid id, Guid tenantId);
    Task<IEnumerable<KnowledgeArticle>> GetAllAsync(Guid tenantId);
    Task<KnowledgeArticle> CreateAsync(KnowledgeArticle article);
    Task<KnowledgeArticle> UpdateAsync(KnowledgeArticle article);
    Task DeleteAsync(Guid id, Guid tenantId);
    Task<IEnumerable<SearchResult>> SearchByEmbeddingAsync(float[] embedding, Guid tenantId, int topK);
}
