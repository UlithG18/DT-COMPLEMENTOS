namespace PQRSPlatform.Application.DTOs;

public record TenantProvisioningResponse
{
    public Guid TenantId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public string[] AllowedDomains { get; init; } = [];
    public string AdminEmail { get; init; } = string.Empty;
}
