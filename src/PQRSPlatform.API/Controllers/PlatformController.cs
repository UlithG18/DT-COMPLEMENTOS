using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;
using PQRSPlatform.Domain.Interfaces;

namespace PQRSPlatform.API.Controllers;

[ApiController]
[Route("api/v1/platform/tenants")]
[Authorize(Roles = "SuperAdmin")]
public class PlatformController : ControllerBase
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IUserRepository _userRepository;

    public PlatformController(ITenantRepository tenantRepository, IUserRepository userRepository)
    {
        _tenantRepository = tenantRepository;
        _userRepository = userRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetTenants()
    {
        var tenants = await _tenantRepository.GetAllAsync();
        return Ok(tenants.Select(tenant => new
        {
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.ApiKey,
            tenant.AllowedDomains,
            tenant.IsActive,
            tenant.CreatedAt
        }));
    }

    [HttpPost]
    public async Task<IActionResult> CreateTenant([FromBody] CreateTenantRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)
            || string.IsNullOrWhiteSpace(request.Slug)
            || string.IsNullOrWhiteSpace(request.AdminEmail)
            || string.IsNullOrWhiteSpace(request.AdminFullName)
            || request.AdminPassword.Length < 8)
        {
            return BadRequest(new { message = "Tenant name, slug, admin details and an 8-character password are required." });
        }

        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await _tenantRepository.GetBySlugAsync(slug) is not null)
        {
            return Conflict(new { message = "A tenant with this slug already exists." });
        }

        var domains = request.AllowedDomains
            .Where(domain => !string.IsNullOrWhiteSpace(domain))
            .Select(domain => domain.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var tenant = await _tenantRepository.CreateAsync(new Tenant
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Slug = slug,
            ApiKey = $"{slug}-{Guid.NewGuid():N}",
            AllowedDomains = domains,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });

        var email = request.AdminEmail.Trim().ToLowerInvariant();
        await _userRepository.CreateAsync(new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.Id,
            Email = email,
            PasswordHash = AuthService.HashPassword(request.AdminPassword),
            FullName = request.AdminFullName.Trim(),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });

        return Created($"/api/v1/platform/tenants/{tenant.Id}", new TenantProvisioningResponse
        {
            TenantId = tenant.Id,
            Name = tenant.Name,
            Slug = tenant.Slug,
            ApiKey = tenant.ApiKey,
            AllowedDomains = tenant.AllowedDomains,
            AdminEmail = email
        });
    }
}
