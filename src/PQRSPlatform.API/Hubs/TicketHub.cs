using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PQRSPlatform.API.Hubs;

[Authorize]
public class TicketHub : Hub
{
    public async Task JoinTenantGroup()
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrEmpty(tenantId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant_{tenantId}");
        }
    }

    public async Task NotifyTicketCreated(string ticketJson)
    {
        await SendToOwnTenantAsync("TicketCreated", ticketJson);
    }

    public async Task NotifyTicketUpdated(string ticketJson)
    {
        await SendToOwnTenantAsync("TicketUpdated", ticketJson);
    }

    public override async Task OnConnectedAsync()
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrEmpty(tenantId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant_{tenantId}");
        }

        await base.OnConnectedAsync();
    }

    private async Task SendToOwnTenantAsync(string method, string ticketJson)
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrEmpty(tenantId))
        {
            await Clients.Group($"tenant_{tenantId}").SendAsync(method, ticketJson);
        }
    }
}