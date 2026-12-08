using RequestsManagement.Core.Common.DbEntities;

namespace RequestsManagement.Core.DB.Infrastructure;

/// <summary>
/// Internal result from repository for paginated queries.
/// </summary>
public class PaginatedResult
{
    public List<Request> Items { get; set; } = new();
    public int TotalCount { get; set; }
}
