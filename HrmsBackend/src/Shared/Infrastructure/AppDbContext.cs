
using System.Reflection;
using Hrms.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Shared.Infrastructure;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ICurrentUser currentUser)
    : DbContext(options)
{
    private Guid CurrentOrganizationId => currentUser.OrganizationId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);

        base.OnModelCreating(modelBuilder);

        var method = typeof(AppDbContext).GetMethod(
            nameof(ApplyTenantFilter),
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;

            if (typeof(ITenantScoped).IsAssignableFrom(clrType)
                && entityType.BaseType is null
                && !entityType.IsOwned())
            {
                method.MakeGenericMethod(clrType)
                    .Invoke(this, [modelBuilder]);
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceTenantRules();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnforceTenantRules();

        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken);
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantScoped
    {
        modelBuilder.Entity<TEntity>()
            .HasQueryFilter("Tenant", e =>
                e.OrganizationId == CurrentOrganizationId);
    }

    private void EnforceTenantRules()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantScoped>())
        {
            if (entry.State == EntityState.Added)
            {
                if (CurrentOrganizationId == Guid.Empty)
                {
                    throw new InvalidOperationException(
                        "Current organization cannot be empty.");
                }

                entry.Entity.OrganizationId = CurrentOrganizationId;
            }

            if (entry.State == EntityState.Modified)
            {
                var property = entry.Property(e => e.OrganizationId);

                if (!Equals(property.OriginalValue, property.CurrentValue))
                {
                    throw new InvalidOperationException(
                        "OrganizationId cannot be modified.");
                }
            }
        }
    }
}
