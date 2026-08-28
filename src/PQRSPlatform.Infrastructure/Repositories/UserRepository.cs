using Microsoft.EntityFrameworkCore;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id, Guid tenantId)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId);
    }

    public async Task<User?> GetByEmailAsync(string email, Guid tenantId)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.TenantId == tenantId);
    }

    public async Task<User> CreateAsync(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<User> UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
        return user;
    }
}
