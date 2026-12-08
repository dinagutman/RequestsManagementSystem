using System.ComponentModel.DataAnnotations;

namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// Request DTO for updating request status.
/// ID comes from the route parameter.
/// </summary>
public class UpdateStatusRequest
{
    [Range(0, 3, ErrorMessage = "Invalid status value. Must be between 0 and 3.")]
    public int Status { get; set; }

    [Required(ErrorMessage = "RowVersion is required for concurrency control.")]
    [MinLength(1, ErrorMessage = "RowVersion cannot be empty.")]
    public string RowVersion { get; set; } = string.Empty;
}
