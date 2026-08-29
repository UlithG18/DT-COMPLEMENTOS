using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using PQRSPlatform.API.Hubs;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;
using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.API.Controllers;

[ApiController]
[Route("api/v1/tickets")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly TicketService _ticketService;
    private readonly IHubContext<TicketHub> _hubContext;

    public TicketsController(TicketService ticketService, IHubContext<TicketHub> hubContext)
    {
        _ticketService = ticketService;
        _hubContext = hubContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] TicketStatus? status = null,
        [FromQuery] TicketPriority? priority = null)
    {
        var tickets = await _ticketService.GetAllTicketsAsync(status, priority);
        return Ok(tickets);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var ticket = await _ticketService.GetTicketByIdAsync(id);
        if (ticket is null)
            return NotFound(new { message = "Ticket not found." });

        return Ok(ticket);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request)
    {
        var ticket = await _ticketService.CreateTicketAsync(request);

        var tenantId = HttpContext.Items["TenantId"]?.ToString() ?? string.Empty;
        var json = JsonSerializer.Serialize(ticket);
        await _hubContext.Clients.Group($"tenant_{tenantId}").SendAsync("TicketCreated", json);

        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] TicketStatusUpdateRequest request)
    {
        var ticket = await _ticketService.UpdateTicketStatusAsync(id, request.Status);
        if (ticket is null)
            return NotFound(new { message = "Ticket not found." });

        var tenantId = HttpContext.Items["TenantId"]?.ToString() ?? string.Empty;
        var json = JsonSerializer.Serialize(ticket);
        await _hubContext.Clients.Group($"tenant_{tenantId}").SendAsync("TicketUpdated", json);

        return Ok(ticket);
    }

    [HttpPost("{id:guid}/triage")]
    public async Task<IActionResult> Triage(Guid id)
    {
        var ticket = await _ticketService.TriageTicketAsync(id);
        if (ticket is null)
            return NotFound(new { message = "Ticket not found." });

        return Ok(ticket);
    }
}

public record TicketStatusUpdateRequest
{
    public TicketStatus Status { get; init; }
}
