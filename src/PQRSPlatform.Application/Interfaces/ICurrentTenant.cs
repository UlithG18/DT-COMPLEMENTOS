namespace PQRSPlatform.Application.Interfaces;

public interface ICurrentTenant
{
    Guid? TenantId { get; }
}
