namespace PQRSPlatform.Application.DTOs;

public record ChatRequest
{
    public string Message { get; init; } = string.Empty;
}
