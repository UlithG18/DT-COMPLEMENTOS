using Microsoft.Extensions.DependencyInjection;
using PQRSPlatform.Application.Services;

namespace PQRSPlatform.Application.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<TicketService>();
        services.AddScoped<KnowledgeBaseService>();
        services.AddScoped<AiChatService>();
        services.AddScoped<AuthService>();

        return services;
    }
}
