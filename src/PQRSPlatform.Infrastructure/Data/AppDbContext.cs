using Microsoft.EntityFrameworkCore;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;
using Pgvector;

namespace PQRSPlatform.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();
    public DbSet<TicketResponse> TicketResponses => Set<TicketResponse>();
    public DbSet<TicketDeflection> TicketDeflections => Set<TicketDeflection>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("vector");

        // --- Tenant ---
        modelBuilder.Entity<Tenant>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.Slug).IsUnique();
            e.HasIndex(t => t.ApiKey).IsUnique();
            e.Property(t => t.Name).HasMaxLength(200).IsRequired();
            e.Property(t => t.Slug).HasMaxLength(200).IsRequired();
            e.Property(t => t.ApiKey).HasMaxLength(200).IsRequired();
            e.Property(t => t.AllowedDomains).HasColumnType("text[]");
        });

        // --- User ---
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => new { u.TenantId, u.Id });
            e.HasIndex(u => new { u.TenantId, u.Email }).IsUnique();
            e.Property(u => u.Email).HasMaxLength(300).IsRequired();
            e.Property(u => u.FullName).HasMaxLength(300).IsRequired();
            e.Property(u => u.PasswordHash).IsRequired();
            e.Property(u => u.Role).HasColumnType("user_role");
            e.HasOne(u => u.Tenant).WithMany().HasForeignKey(u => u.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(u => u.Tenant!.IsActive);
        });

        // --- Ticket ---
        modelBuilder.Entity<Ticket>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => new { t.TenantId, t.Id });
            e.HasIndex(t => new { t.TenantId, t.Status });
            e.HasIndex(t => new { t.TenantId, t.Priority });
            e.Property(t => t.Title).HasMaxLength(500).IsRequired();
            e.Property(t => t.Description).IsRequired();
            e.Property(t => t.Type).HasColumnType("ticket_type");
            e.Property(t => t.Priority).HasColumnType("ticket_priority");
            e.Property(t => t.Status).HasColumnType("ticket_status");
            e.Property(t => t.Sentiment).HasColumnType("sentiment_type");
            e.Property(t => t.Summary).HasMaxLength(2000);
            e.Property(t => t.CustomerName).HasMaxLength(300);
            e.Property(t => t.CustomerEmail).HasMaxLength(300);
            e.Property(t => t.SubmittedBy).HasMaxLength(300);
            e.HasOne(t => t.Tenant).WithMany().HasForeignKey(t => t.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.Agent).WithMany().HasForeignKey(t => t.AgentId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(t => t.Responses).WithOne(r => r.Ticket).HasForeignKey(r => r.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(t => t.Tenant!.IsActive);
        });

        // --- KnowledgeArticle ---
        modelBuilder.Entity<KnowledgeArticle>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => new { a.TenantId, a.Id });
            e.HasIndex(a => new { a.TenantId, a.Category });
            e.Property(a => a.Title).HasMaxLength(500).IsRequired();
            e.Property(a => a.Content).IsRequired();
            e.Property(a => a.Category).HasMaxLength(200).IsRequired();
            e.Property(a => a.Embedding).HasColumnType("vector(1536)");
            e.HasOne(a => a.Tenant).WithMany().HasForeignKey(a => a.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(a => a.Tenant!.IsActive);
        });

        // --- TicketResponse ---
        modelBuilder.Entity<TicketResponse>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => new { r.TenantId, r.Id });
            e.HasIndex(r => new { r.TicketId, r.TenantId });
            e.Property(r => r.Message).IsRequired();
            e.HasOne(r => r.Ticket).WithMany(t => t.Responses).HasForeignKey(r => r.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Author).WithMany().HasForeignKey(r => r.AuthorId).OnDelete(DeleteBehavior.SetNull);
            e.HasQueryFilter(r => r.Ticket!.Tenant!.IsActive);
        });

        // --- TicketDeflection ---
        modelBuilder.Entity<TicketDeflection>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasIndex(d => new { d.TenantId, d.Id });
            e.Property(d => d.Message).HasMaxLength(2000);
            e.HasOne(d => d.Tenant).WithMany().HasForeignKey(d => d.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(d => d.Tenant!.IsActive);
        });
    }
}
