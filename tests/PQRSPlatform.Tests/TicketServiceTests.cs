using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;

namespace PQRSPlatform.Tests;

public class TicketServiceTests
{
    private readonly FakeTicketRepository _tickets;
    private readonly FakeDeflectionRepository _deflections;
    private readonly FakeAiService _ai;
    private readonly FakeCurrentTenant _currentTenant;
    private readonly TicketService _service;

    public TicketServiceTests()
    {
        _tickets = new FakeTicketRepository();
        _deflections = new FakeDeflectionRepository();
        _ai = new FakeAiService();
        _currentTenant = new FakeCurrentTenant { TenantId = TestTenantIds.TenantA };
        _service = new TicketService(_tickets, _deflections, _ai, _currentTenant);
    }

    private static CreateTicketRequest TicketRequest() => new()
    {
        Title = "Refund request",
        Description = "I want a refund for my last order.",
        CustomerName = "Jane Doe",
        CustomerEmail = "jane@example.com",
        SubmittedBy = "widget-user"
    };

    [Fact]
    public async Task CreateTicketAsync_AppliesAutoTriageFromAiService()
    {
        var created = await _service.CreateTicketAsync(TicketRequest());

        Assert.Equal(TicketType.Question, created.Type);
        Assert.Equal(TicketPriority.Low, created.Priority);
        Assert.Equal(Sentiment.Positive, created.Sentiment);
        Assert.Equal("sum", created.Summary);
        Assert.Equal("Jane Doe", created.CustomerName);
        Assert.Equal("jane@example.com", created.CustomerEmail);
        Assert.Equal(TicketStatus.Open, created.Status);

        var stored = _tickets.Tickets.Single();
        Assert.Equal(TestTenantIds.TenantA, stored.TenantId);
    }

    [Fact]
    public async Task CreateTicketAsync_FallsBackToDefaults_WhenAiServiceFails()
    {
        _ai.ThrowOnClassify = true;

        var created = await _service.CreateTicketAsync(TicketRequest());

        Assert.Equal(TicketType.Other, created.Type);
        Assert.Equal(TicketPriority.Medium, created.Priority);
        Assert.Equal(Sentiment.Neutral, created.Sentiment);
        Assert.Equal(string.Empty, created.Summary);
    }

    [Fact]
    public async Task GetTicketByIdAsync_IsolatesByTenant()
    {
        var tenantATicket = await _service.CreateTicketAsync(TicketRequest());
        _currentTenant.TenantId = TestTenantIds.TenantB;

        var tenantBView = await _service.GetTicketByIdAsync(tenantATicket.Id);

        Assert.Null(tenantBView);
    }

    [Fact]
    public async Task GetAllTicketsAsync_FiltersByStatusAndPriority()
    {
        await CreateTicketAsyncWith(TicketPriority.High);
        await CreateTicketAsyncWith(TicketPriority.High);
        await CreateTicketAsyncWith(TicketPriority.Low);

        var high = await _service.GetAllTicketsAsync(priority: TicketPriority.High);
        var opened = await _service.GetAllTicketsAsync(status: TicketStatus.Open);
        var resolvedHigh = await _service.GetAllTicketsAsync(status: TicketStatus.Resolved, priority: TicketPriority.High);

        Assert.Equal(2, high.Count());
        Assert.Equal(3, opened.Count());
        Assert.Empty(resolvedHigh);
    }

    [Fact]
    public async Task GetAllTicketsAsync_ScopeIsLimitedToCurrentTenant()
    {
        _currentTenant.TenantId = TestTenantIds.TenantB;
        await _service.CreateTicketAsync(TicketRequest());

        _currentTenant.TenantId = TestTenantIds.TenantA;

        var tickets = await _service.GetAllTicketsAsync();

        Assert.Empty(tickets);
    }

    [Fact]
    public async Task UpdateTicketStatusAsync_IsolatesByTenant()
    {
        var ticket = await _service.CreateTicketAsync(TicketRequest());
        _currentTenant.TenantId = TestTenantIds.TenantB;

        var result = await _service.UpdateTicketStatusAsync(ticket.Id, TicketStatus.Resolved);

        Assert.Null(result);
        Assert.Equal(TicketStatus.Open, _tickets.Tickets.Single().Status);
    }

    [Fact]
    public async Task TriageTicketAsync_ReclassifiesExistingTicket()
    {
        var ticket = await _service.CreateTicketAsync(TicketRequest());
        _ai.OnClassify = _ => Task.FromResult(new Domain.Models.TicketClassification
        {
            Type = TicketType.Complaint,
            Priority = TicketPriority.Critical,
            Sentiment = Sentiment.Negative,
            Summary = "updated summary"
        });

        var result = await _service.TriageTicketAsync(ticket.Id);

        Assert.NotNull(result);
        Assert.Equal(TicketType.Complaint, result!.Type);
        Assert.Equal(TicketPriority.Critical, result.Priority);
        Assert.Equal(Sentiment.Negative, result.Sentiment);
        Assert.Equal("updated summary", result.Summary);
    }

    [Fact]
    public async Task RecordDeflectionAsync_StoresMetricForCurrentTenant()
    {
        var countA = await _service.RecordDeflectionAsync("How to reset my password?");
        var countA2 = await _service.RecordDeflectionAsync("How to update my address?");

        _currentTenant.TenantId = TestTenantIds.TenantB;
        var countB = await _service.RecordDeflectionAsync("Other tenant question");

        Assert.Equal(1, countA);
        Assert.Equal(2, countA2);
        Assert.Equal(1, countB);
        Assert.Equal(2, _deflections.Deflections.Count(d => d.TenantId == TestTenantIds.TenantA));
        Assert.Equal(1, _deflections.Deflections.Count(d => d.TenantId == TestTenantIds.TenantB));
    }

    private async Task CreateTicketAsyncWith(TicketPriority priority)
    {
        _ai.OnClassify = _ => Task.FromResult(new Domain.Models.TicketClassification
        {
            Type = TicketType.Question,
            Priority = priority,
            Sentiment = Sentiment.Neutral,
            Summary = "summary"
        });
        await _service.CreateTicketAsync(TicketRequest());
    }
}