using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PQRSPlatform.API.Hubs;

[Authorize]
public class TicketHub : Hub
{
    public async Task JoinTenantGroup(string tenantId)
    {
        if (Guid.TryParse(tenantId, out var parsed))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant_{parsed}");
        }
    }

    public async Task NotifyTicketCreated(string tenantId, string ticketJson)
    {
        await Clients.Group($"tenant_{tenantId}").SendAsync("TicketCreated", ticketJson);
    }

    public async Task NotifyTicketUpdated(string tenantId, string ticketJson)
    {
        await Clients.Group($"tenant_{tenantId}").SendAsync("TicketUpdated", ticketJson);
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
}
