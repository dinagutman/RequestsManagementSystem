namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// Response DTO for getting a single request.
/// </summary>
public class GetRequestByIdResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public RequestDto? Data { get; set; }
}
