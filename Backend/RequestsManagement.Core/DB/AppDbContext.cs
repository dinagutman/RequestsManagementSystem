using Microsoft.EntityFrameworkCore;
using RequestsManagement.Core.Common.DbEntities;

namespace RequestsManagement.Core.DB;

/// <summary>
/// Entity Framework Core DbContext for the application.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Request> Requests => Set<Request>();

    public DbSet<RequestStatusHistory> RequestStatusHistory => Set<RequestStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Column configuration is done via Data Annotations on the entities.
        // Indexes and relationships are configured here (Fluent API is required for them).
        // Every index backs a concrete query - see docs/PERFORMANCE.md.
        modelBuilder.Entity<Request>(entity =>
        {
            // Default list view: ORDER BY CreatedAt DESC + paging; date-range filter.
            entity.HasIndex(r => r.CreatedAt);

            // Filter by status / priority + default sort, GROUP BY for aggregations.
            entity.HasIndex(r => new { r.Status, r.CreatedAt });
            entity.HasIndex(r => new { r.Priority, r.CreatedAt });

            // Exact-match filters on organization / handler + default sort.
            entity.HasIndex(r => new { r.OrganizationName, r.CreatedAt });
            entity.HasIndex(r => new { r.AssignedTo, r.CreatedAt });
        });

        modelBuilder.Entity<RequestStatusHistory>(entity =>
        {
            entity.ToTable("RequestStatusHistory");

            entity.HasOne<Request>()
                .WithMany()
                .HasForeignKey(h => h.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            // History endpoint: WHERE RequestId = @id ORDER BY ChangedAt DESC
            entity.HasIndex(h => new { h.RequestId, h.ChangedAt });
        });
    }
}
