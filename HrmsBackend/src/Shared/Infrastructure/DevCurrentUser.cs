using Hrms.Shared.Contracts;

namespace Hrms.Shared.Infrastructure;

/// <summary>
/// Temporary current user until JWT auth lands in P1.
/// </summary>
public sealed class DevCurrentUser : ICurrentUser
{
    public Guid OrganizationId { get; } = Guid.Empty;
}
