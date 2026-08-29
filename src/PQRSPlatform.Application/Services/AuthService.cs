using System.Security.Cryptography;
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

    private const int Pbkdf2Iterations = 100_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"PBKDF2${Pbkdf2Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" || !int.TryParse(parts[1], out var iterations))
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var computed = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(computed, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
