namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// Response DTO for paginated requests.
/// </summary>
public class GetRequestsResponse
{
    public List<RequestDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}
