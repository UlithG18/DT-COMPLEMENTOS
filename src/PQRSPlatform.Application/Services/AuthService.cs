using System.Security.Cryptography;
using System.Text;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Interfaces;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;
using PQRSPlatform.Domain.Interfaces;

namespace PQRSPlatform.Application.Services;

public class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly ICurrentTenant _currentTenant;

    public AuthService(
        IUserRepository userRepository,
        ITokenService tokenService,
        ICurrentTenant currentTenant)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _currentTenant = currentTenant;
    }

    public async Task<AuthResponse?> LoginAsync(AuthRequest request)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var user = await _userRepository.GetByEmailAsync(request.Email, tenantId);
        if (user is null || !user.IsActive)
            return null;

        if (!VerifyPassword(request.Password, user.PasswordHash))
            return null;

        var token = _tokenService.GenerateToken(user);

        return new AuthResponse
        {
            Token = token,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role.ToString()
        };
    }

    public async Task<AuthResponse> RegisterAsync(AuthRequest request, string fullName, UserRole role = UserRole.Agent)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new InvalidOperationException("Tenant context is required.");

        var existing = await _userRepository.GetByEmailAsync(request.Email, tenantId);
        if (existing is not null)
            throw new InvalidOperationException("A user with this email already exists in this tenant.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = request.Email,
            PasswordHash = HashPassword(request.Password),
            FullName = fullName,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _userRepository.CreateAsync(user);
        var token = _tokenService.GenerateToken(created);

        return new AuthResponse
        {
            Token = token,
            Email = created.Email,
            FullName = created.FullName,
            Role = created.Role.ToString()
        };
    }

    private static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }

    private static bool VerifyPassword(string password, string hash)
    {
        var computed = HashPassword(password);
        return computed == hash;
    }
}
