using Hrms.Shared.Contracts;

namespace Hrms.Shared.Infrastructure;

/// <summary>
/// Design-time stub so EF migrations can construct AppDbContext with no HTTP user.
/// </summary>
public sealed class DesignTimeCurrentUser : ICurrentUser
{
    public Guid OrganizationId { get; } = Guid.Empty;
}
