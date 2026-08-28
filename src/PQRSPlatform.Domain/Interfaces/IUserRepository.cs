using PQRSPlatform.Domain.Entities;

namespace PQRSPlatform.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, Guid tenantId);
    Task<User?> GetByEmailAsync(string email, Guid tenantId);
    Task<User> CreateAsync(User user);
    Task<User> UpdateAsync(User user);
}
