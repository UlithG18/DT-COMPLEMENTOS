namespace PQRSPlatform.Application.DTOs;

public record CreateTicketRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string SubmittedBy { get; init; } = string.Empty;
}
