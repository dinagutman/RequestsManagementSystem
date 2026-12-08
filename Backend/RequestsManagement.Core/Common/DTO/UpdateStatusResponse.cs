namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// Response DTO for status update operation.
/// </summary>
public class UpdateStatusResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public ErrorCode ErrorCode { get; set; } = ErrorCode.None;
    public RequestDto? Data { get; set; }
}
