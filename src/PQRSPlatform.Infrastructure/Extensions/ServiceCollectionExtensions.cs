using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PQRSPlatform.Application.Interfaces;
using PQRSPlatform.Application.Services;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Infrastructure.Data;
using PQRSPlatform.Infrastructure.Repositories;
using PQRSPlatform.Infrastructure.Services;

namespace PQRSPlatform.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
            }));

        services.AddHttpClient<IAiService, OpenAiService>();

        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ITicketResponseRepository, TicketResponseRepository>();
        services.AddScoped<IKnowledgeArticleRepository, KnowledgeArticleRepository>();

        services.AddSingleton<ICurrentTenant, CurrentTenant>();

        return services;
    }
}
