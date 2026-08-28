namespace PQRSPlatform.Application.DTOs;

public record ChatResponse
{
    public string Reply { get; init; } = string.Empty;
    public Guid? TicketId { get; init; }
}
