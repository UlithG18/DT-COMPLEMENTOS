using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.Domain.Interfaces;

public interface ITicketRepository
{
    Task<Ticket?> GetByIdAsync(Guid id, Guid tenantId);
    Task<IEnumerable<Ticket>> GetAllAsync(Guid tenantId, TicketStatus? status = null, TicketPriority? priority = null);
    Task<Ticket> CreateAsync(Ticket ticket);
    Task<Ticket> UpdateAsync(Ticket ticket);
    Task<IEnumerable<Ticket>> GetByStatusAsync(Guid tenantId, TicketStatus status);
}