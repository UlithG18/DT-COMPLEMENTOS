using Microsoft.EntityFrameworkCore;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.Infrastructure.Repositories;

public class TicketRepository : ITicketRepository
{
    private readonly AppDbContext _context;

    public TicketRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Ticket?> GetByIdAsync(Guid id, Guid tenantId)
    {
        return await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId);
    }

    public async Task<IEnumerable<Ticket>> GetAllAsync(Guid tenantId, TicketStatus? status = null, TicketPriority? priority = null)
    {
        var query = _context.Tickets.Where(t => t.TenantId == tenantId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (priority.HasValue)
            query = query.Where(t => t.Priority == priority.Value);

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<Ticket> CreateAsync(Ticket ticket)
    {
        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();
        return ticket;
    }

    public async Task<Ticket> UpdateAsync(Ticket ticket)
    {
        _context.Tickets.Update(ticket);
        await _context.SaveChangesAsync();
        return ticket;
    }

    public async Task<IEnumerable<Ticket>> GetByStatusAsync(Guid tenantId, TicketStatus status)
    {
        return await _context.Tickets
            .Where(t => t.TenantId == tenantId && t.Status == status)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }
}
