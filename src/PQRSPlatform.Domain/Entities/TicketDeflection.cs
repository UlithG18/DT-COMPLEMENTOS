namespace PQRSPlatform.Domain.Entities;

public class TicketDeflection
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
}