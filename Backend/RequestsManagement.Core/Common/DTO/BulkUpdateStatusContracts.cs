namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// Body of PATCH /api/requests/status - updates the status of up to 100 requests.
/// Each item carries the RowVersion the client last read, so every item is concurrency-checked.
/// </summary>
public class BulkUpdateStatusRequest
{
    public const int MaxItems = 100;

    public int Status { get; set; }

    public List<BulkUpdateStatusItem> Items { get; set; } = new();
}

public class BulkUpdateStatusItem
{
    public int Id { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

/// <summary>Outcome of a single item in a bulk update (Partial Success).</summary>
public class BulkUpdateItemResult
{
    public int Id { get; set; }
    public bool Success { get; set; }
    public ErrorCode ErrorCode { get; set; } = ErrorCode.None;
    public string? Message { get; set; }
    public RequestDto? Data { get; set; }
}

public class BulkUpdateStatusResponse
{
    public int Total { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public List<BulkUpdateItemResult> Results { get; set; } = new();
}
