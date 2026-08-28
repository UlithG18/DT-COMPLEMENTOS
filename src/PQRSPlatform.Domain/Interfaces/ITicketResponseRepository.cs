using PQRSPlatform.Domain.Entities;

namespace PQRSPlatform.Domain.Interfaces;

public interface ITicketResponseRepository
{
    Task<IEnumerable<TicketResponse>> GetByTicketIdAsync(Guid ticketId, Guid tenantId);
    Task<TicketResponse> CreateAsync(TicketResponse response);
}
