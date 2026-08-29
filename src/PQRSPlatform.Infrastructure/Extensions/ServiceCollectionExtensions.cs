using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.NameTranslation;
using PQRSPlatform.Application.Interfaces;
using PQRSPlatform.Application.Services;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Domain.Enums;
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
        var enumNameTranslator = new NpgsqlNullNameTranslator();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions => npgsqlOptions
                .UseVector()
                .MapEnum<UserRole>("user_role", nameTranslator: enumNameTranslator)
                .MapEnum<TicketType>("ticket_type", nameTranslator: enumNameTranslator)
                .MapEnum<TicketPriority>("ticket_priority", nameTranslator: enumNameTranslator)
                .MapEnum<TicketStatus>("ticket_status", nameTranslator: enumNameTranslator)
                .MapEnum<Sentiment>("sentiment_type", nameTranslator: enumNameTranslator)));

        services.AddHttpClient<IAiService, OpenAiService>();

        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ITicketResponseRepository, TicketResponseRepository>();
        services.AddScoped<IKnowledgeArticleRepository, KnowledgeArticleRepository>();
        services.AddScoped<ITicketDeflectionRepository, TicketDeflectionRepository>();

        services.AddSingleton<ICurrentTenant, CurrentTenant>();

        return services;
    }
}
