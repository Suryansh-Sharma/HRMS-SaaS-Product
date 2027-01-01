namespace Hrms.Shared.Contracts;

/// <summary>
/// Server-side identity of the caller. OrganizationId comes from the token, never from the request.
/// </summary>
public interface ICurrentUser
{
    Guid OrganizationId { get; }
}
