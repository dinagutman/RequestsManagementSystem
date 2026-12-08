using RequestsManagement.Core.Common.DbEntities;

namespace RequestsManagement.Core.Common.Domain;

/// <summary>
/// The status workflow - single source of truth.
/// The server enforces it, and every RequestDto carries the allowed next statuses
/// so the client does not duplicate these rules.
/// </summary>
public static class StatusTransitions
{
    private static readonly IReadOnlyDictionary<RequestStatus, RequestStatus[]> Allowed =
        new Dictionary<RequestStatus, RequestStatus[]>
        {
            [RequestStatus.New] = [RequestStatus.InProgress, RequestStatus.Waiting],
            [RequestStatus.InProgress] = [RequestStatus.Waiting, RequestStatus.Completed],
            [RequestStatus.Waiting] = [RequestStatus.InProgress, RequestStatus.Completed],
            // A completed request can only be re-opened back to InProgress.
            [RequestStatus.Completed] = [RequestStatus.InProgress]
        };

    public static IReadOnlyList<RequestStatus> GetAllowedNext(RequestStatus from) => Allowed[from];

    /// <summary>Changing to the same status is not a transition and is not allowed.</summary>
    public static bool IsAllowed(RequestStatus from, RequestStatus to) => Allowed[from].Contains(to);
}
