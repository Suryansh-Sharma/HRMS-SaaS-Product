namespace Hrms.Shared.Contracts;

/// <summary>
/// Tenant-owned row. OrganizationId is a real column, never inferred through a join.
/// Organizations itself is the tenant and does not implement this interface.
/// </summary>
public interface ITenantScoped
{
    Guid OrganizationId { get; set; }
}
