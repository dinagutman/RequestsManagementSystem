using System.ComponentModel.DataAnnotations;

namespace RequestsManagement.Core.Common.DbEntities;

/// <summary>
/// Entity representing a request/inquiry in the system.
/// </summary>
public class Request
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string OrganizationName { get; set; } = string.Empty;

    public RequestStatus Status { get; set; } = RequestStatus.New;

    public RequestPriority Priority { get; set; } = RequestPriority.Medium;

    /// <summary>
    /// Name of the handler the request is assigned to. Null = not assigned yet.
    /// </summary>
    [MaxLength(100)]
    public string? AssignedTo { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Row version for optimistic concurrency control.
    /// SQL Server regenerates it on every UPDATE; EF adds "WHERE RowVersion = @original" to updates.
    /// </summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

/// <summary>
/// Status of a request.
/// </summary>
public enum RequestStatus
{
    New = 0,
    InProgress = 1,
    Waiting = 2,
    Completed = 3
}

/// <summary>
/// Priority level of a request.
/// </summary>
public enum RequestPriority
{
    Low = 0,
    Medium = 1,
    High = 2
}
