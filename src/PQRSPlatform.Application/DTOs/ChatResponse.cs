namespace PQRSPlatform.Application.DTOs;

public record ChatResponse
{
    public string Reply { get; init; } = string.Empty;
    public bool HasContext { get; init; }
}