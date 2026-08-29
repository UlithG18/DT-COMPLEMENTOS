using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.Application.DTOs;

public record TicketResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public TicketType Type { get; init; }
    public TicketPriority Priority { get; init; }
    public TicketStatus Status { get; init; }
    public Sentiment Sentiment { get; init; }
    public string Summary { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public bool ResolvedByRag { get; init; }
    public string SubmittedBy { get; init; } = string.Empty;
    public Guid? AgentId { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}