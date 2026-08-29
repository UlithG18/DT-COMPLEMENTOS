using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.Domain.Entities;

public class Ticket
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketType Type { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public Sentiment Sentiment { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public bool ResolvedByRag { get; set; }
    public string SubmittedBy { get; set; } = string.Empty;
    public Guid? AgentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
    public User? Agent { get; set; }
    public ICollection<TicketResponse> Responses { get; set; } = new List<TicketResponse>();
}
