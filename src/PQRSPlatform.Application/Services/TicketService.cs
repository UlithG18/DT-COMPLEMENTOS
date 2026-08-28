using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Interfaces;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;
using PQRSPlatform.Domain.Interfaces;
using TicketResponseDto = PQRSPlatform.Application.DTOs.TicketResponse;

namespace PQRSPlatform.Application.Services;

public class TicketService
{
    private readonly ITicketRepository _ticketRepository;
    private readonly IAiService _aiService;
    private readonly ICurrentTenant _currentTenant;

    public TicketService(
        ITicketRepository ticketRepository,
        IAiService aiService,
        ICurrentTenant currentTenant)
    {
        _ticketRepository = ticketRepository;
        _aiService = aiService;
        _currentTenant = currentTenant;
    }

    public async Task<TicketResponseDto> CreateTicketAsync(CreateTicketRequest request)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = request.Title,
            Description = request.Description,
            SubmittedBy = request.SubmittedBy,
            Status = TicketStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var created = await _ticketRepository.CreateAsync(ticket);
        return MapToResponse(created);
    }

    public async Task<TicketResponseDto?> GetTicketByIdAsync(Guid id)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var ticket = await _ticketRepository.GetByIdAsync(id, tenantId);
        return ticket is null ? null : MapToResponse(ticket);
    }

    public async Task<IEnumerable<TicketResponseDto>> GetAllTicketsAsync()
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var tickets = await _ticketRepository.GetAllAsync(tenantId);
        return tickets.Select(MapToResponse);
    }

    public async Task<TicketResponseDto?> UpdateTicketStatusAsync(Guid id, TicketStatus status)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var ticket = await _ticketRepository.GetByIdAsync(id, tenantId);
        if (ticket is null) return null;

        ticket.Status = status;
        ticket.UpdatedAt = DateTime.UtcNow;

        var updated = await _ticketRepository.UpdateAsync(ticket);
        return MapToResponse(updated);
    }

    public async Task<TicketResponseDto?> TriageTicketAsync(Guid id)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var ticket = await _ticketRepository.GetByIdAsync(id, tenantId);
        if (ticket is null) return null;

        var classification = await _aiService.ClassifyTicketAsync(ticket.Description);

        ticket.Type = classification.Type;
        ticket.Priority = classification.Priority;
        ticket.Sentiment = classification.Sentiment;
        ticket.Summary = classification.Summary;
        ticket.UpdatedAt = DateTime.UtcNow;

        var updated = await _ticketRepository.UpdateAsync(ticket);
        return MapToResponse(updated);
    }

    private static TicketResponseDto MapToResponse(Ticket ticket) => new()
    {
        Id = ticket.Id,
        Title = ticket.Title,
        Description = ticket.Description,
        Type = ticket.Type,
        Priority = ticket.Priority,
        Status = ticket.Status,
        Sentiment = ticket.Sentiment,
        Summary = ticket.Summary,
        SubmittedBy = ticket.SubmittedBy,
        AgentId = ticket.AgentId,
        CreatedAt = ticket.CreatedAt,
        UpdatedAt = ticket.UpdatedAt
    };
}
