namespace PQRSPlatform.Domain.Entities;

public class TicketResponse
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid TenantId { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? AuthorId { get; set; }
    public bool IsFromAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
    public Ticket? Ticket { get; set; }
    public User? Author { get; set; }
}
