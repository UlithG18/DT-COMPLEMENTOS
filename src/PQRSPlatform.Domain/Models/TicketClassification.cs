using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.Domain.Models;

public record TicketClassification
{
    public TicketType Type { get; init; }
    public TicketPriority Priority { get; init; }
    public Sentiment Sentiment { get; init; }
    public string Summary { get; init; } = string.Empty;
}
