using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.Application.DTOs;

public record RegisterRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public UserRole Role { get; init; } = UserRole.Agent;
}
