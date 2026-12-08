namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// DTO for displaying request data.
/// </summary>
public class RequestDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public int Status { get; set; }
    public int Priority { get; set; }
    public string? AssignedTo { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Base64 RowVersion - must be sent back on update.</summary>
    public string RowVersion { get; set; } = string.Empty;

    /// <summary>Statuses this request may move to (server-side workflow rules).</summary>
    public List<int> AllowedNextStatuses { get; set; } = new();
}
