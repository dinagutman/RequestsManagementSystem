namespace RequestsManagement.Core.Common.DTO;

public class StatusHistoryDto
{
    public long Id { get; set; }
    public int RequestId { get; set; }
    public int PreviousStatus { get; set; }
    public int NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
    public string ChangedBy { get; set; } = string.Empty;
}

public class GetStatusHistoryResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<StatusHistoryDto> Data { get; set; } = new();
}

/// <summary>Distinct values for the filter drop-downs.</summary>
public class FilterOptionsDto
{
    public List<string> Organizations { get; set; } = new();
    public List<string> Assignees { get; set; } = new();
}
