using Microsoft.EntityFrameworkCore;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.Infrastructure.Repositories;

public class TicketResponseRepository : ITicketResponseRepository
{
    private readonly AppDbContext _context;

    public TicketResponseRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<TicketResponse>> GetByTicketIdAsync(Guid ticketId, Guid tenantId)
    {
        return await _context.TicketResponses
            .Where(r => r.TicketId == ticketId && r.TenantId == tenantId)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<TicketResponse> CreateAsync(TicketResponse response)
    {
        _context.TicketResponses.Add(response);
        await _context.SaveChangesAsync();
        return response;
    }
}
