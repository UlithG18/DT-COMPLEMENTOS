using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;

namespace PQRSPlatform.API.Controllers;

[ApiController]
[Route("api/v1/widget")]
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

    [HttpPost("rag-search")]
    public async Task<IActionResult> RagSearch([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { message = "Message is required." });

        try
        {
            var result = await _aiChatService.HandleMessageAsync(request);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("tickets")]
    public async Task<IActionResult> CreateTicket([FromBody] CreateTicketRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Description))
            return BadRequest(new { message = "Title and description are required." });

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

    [HttpPost("deflections")]
    public async Task<IActionResult> RecordDeflection([FromBody] DeflectionRequest request)
    {
        try
        {
            var count = await _ticketService.RecordDeflectionAsync(request.Message);
            return Ok(new { deflectedTicketCount = count });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("deflections")]
    public async Task<IActionResult> GetDeflectionCount()
    {
        try
        {
            var count = await _ticketService.GetDeflectionCountAsync();
            return Ok(new { deflectedTicketCount = count });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
