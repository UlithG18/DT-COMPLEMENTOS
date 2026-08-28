using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Models;

namespace PQRSPlatform.Domain.Interfaces;

public interface IAiService
{
    Task<float[]> GenerateEmbeddingAsync(string text);
    Task<TicketClassification> ClassifyTicketAsync(string description);
    Task<IEnumerable<SearchResult>> SearchKnowledgeBaseAsync(float[] embedding, Guid tenantId, int topK);
    Task<string> GenerateRagResponseAsync(string userMessage, string knowledgeContext);
}
