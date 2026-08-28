using Microsoft.AspNetCore.Mvc;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;

namespace PQRSPlatform.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WidgetController : ControllerBase
{
    private readonly AiChatService _aiChatService;
    private readonly TicketService _ticketService;

    public WidgetController(
        AiChatService aiChatService,
        TicketService ticketService)
    {
        _aiChatService = aiChatService;
        _ticketService = ticketService;
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        try
        {
            var result = await _aiChatService.HandleMessageAsync(request, async (message, reply) =>
            {
                var ticketRequest = new CreateTicketRequest
                {
                    Title = "Support Request",
                    Description = message,
                    SubmittedBy = "widget-user"
                };
                var ticket = await _ticketService.CreateTicketAsync(ticketRequest);
                return new Domain.Entities.Ticket
                {
                    Id = ticket.Id,
                    Title = ticket.Title,
                    Description = ticket.Description,
                    SubmittedBy = ticket.SubmittedBy,
                    Status = ticket.Status,
                    CreatedAt = ticket.CreatedAt,
                    UpdatedAt = ticket.UpdatedAt
                };
            });

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("ticket")]
    public async Task<IActionResult> CreateTicket([FromBody] CreateTicketRequest request)
    {
        try
        {
            var ticket = await _ticketService.CreateTicketAsync(request);
            return Ok(ticket);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
