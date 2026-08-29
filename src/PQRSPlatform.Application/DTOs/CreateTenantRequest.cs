namespace PQRSPlatform.Application.DTOs;

public record CreateTenantRequest
{
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string[] AllowedDomains { get; init; } = [];
    public string AdminEmail { get; init; } = string.Empty;
    public string AdminFullName { get; init; } = string.Empty;
    public string AdminPassword { get; init; } = string.Empty;
}
