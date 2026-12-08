using System.ComponentModel.DataAnnotations;

namespace RequestsManagement.Core.Common.DbEntities;

/// <summary>
/// Audit record of a single status change.
/// Saved in the same SaveChanges (same transaction) as the status change itself,
/// so a change can never be persisted without its audit row.
/// </summary>
public class RequestStatusHistory
{
    public long Id { get; set; }

    public int RequestId { get; set; }

    public RequestStatus PreviousStatus { get; set; }

    public RequestStatus NewStatus { get; set; }

    public DateTime ChangedAt { get; set; }

    [Required]
    [MaxLength(100)]
    public string ChangedBy { get; set; } = string.Empty;
}
