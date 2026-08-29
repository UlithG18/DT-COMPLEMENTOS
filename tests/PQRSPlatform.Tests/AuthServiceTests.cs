using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.Tests;

public class AuthServiceTests
{
    private readonly FakeCurrentTenant _currentTenant;
    private readonly FakeUserRepository _users;
    private readonly FakeTokenService _tokens;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _currentTenant = new FakeCurrentTenant { TenantId = TestTenantIds.TenantA };
        _users = new FakeUserRepository();
        _tokens = new FakeTokenService { GeneratedToken = "jwt-token" };
        _service = new AuthService(_users, _tokens, _currentTenant);
    }

    [Fact]
    public async Task RegisterAsync_StoresPbkdf2Hash_AndLoginVerifiesIt()
    {
        var request = new AuthRequest { Email = "agent@demo.com", Password = "P@ssw0rd!" };

        var registered = await _service.RegisterAsync(request, "Agent User", UserRole.Agent);

        Assert.Equal("jwt-token", registered.Token);

        var stored = _users.Users.Single();
        Assert.StartsWith("PBKDF2$100000$", stored.PasswordHash);
        Assert.DoesNotContain(stored.PasswordHash, "P@ssw0rd!");
        Assert.Equal("P@ssw0rd!", request.Password);

        var loggedIn = await _service.LoginAsync(request);
        Assert.NotNull(loggedIn);
        Assert.Equal("agent@demo.com", loggedIn!.Email);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsNull()
    {
        await _service.RegisterAsync(new AuthRequest { Email = "agent@demo.com", Password = "Correct01!" }, "Agent User");

        var result = await _service.LoginAsync(new AuthRequest { Email = "agent@demo.com", Password = "Wrong01!" });

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_WithWrongTenantContext_ReturnsNull()
    {
        await _service.RegisterAsync(new AuthRequest { Email = "agent@demo.com", Password = "Correct01!" }, "Agent User");

        _currentTenant.TenantId = TestTenantIds.TenantB;

        var result = await _service.LoginAsync(new AuthRequest { Email = "agent@demo.com", Password = "Correct01!" });

        Assert.Null(result);
    }

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_Throws()
    {
        var request = new AuthRequest { Email = "agent@demo.com", Password = "Correct01!" };
        await _service.RegisterAsync(request, "User One");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RegisterAsync(request, "User Two"));
    }

    [Fact]
    public async Task VerifyPassword_AcceptsSeedHashFromDatabase()
    {
        var stored = "PBKDF2$100000$DvWAXSlKyLL8QGZnJL0xgg==$W0xMq4xRK3gg5VTR3NuARe2pr5/ujoXWMAvT4cF7t4U=";

        _users.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            TenantId = TestTenantIds.TenantA,
            Email = "admin@demo.com",
            PasswordHash = stored,
            FullName = "Admin",
            Role = UserRole.Admin,
            IsActive = true
        });

        var result = await _service.LoginAsync(new AuthRequest { Email = "admin@demo.com", Password = "Admin123!" });

        Assert.NotNull(result);
    }
}