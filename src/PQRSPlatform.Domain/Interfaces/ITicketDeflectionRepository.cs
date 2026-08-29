using PQRSPlatform.Domain.Entities;

namespace PQRSPlatform.Domain.Interfaces;

public interface ITicketDeflectionRepository
{
    Task CreateAsync(TicketDeflection deflection);
    Task<IEnumerable<TicketDeflection>> GetAllAsync(Guid tenantId);
    Task<int> CountAsync(Guid tenantId);
}