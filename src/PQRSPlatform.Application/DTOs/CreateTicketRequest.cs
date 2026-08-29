namespace PQRSPlatform.Application.DTOs;

public record CreateTicketRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public bool ResolvedByRag { get; init; }
    public string SubmittedBy { get; init; } = string.Empty;
}