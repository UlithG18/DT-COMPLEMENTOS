using PQRSPlatform.Domain.Entities;

namespace PQRSPlatform.Application.Interfaces;

public interface ITokenService
{
    string GenerateToken(User user);
}
