namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// DTO for aggregated statistics. Computed in the database (GROUP BY) and cached.
/// </summary>
public class AggregationDto
{
    public int TotalCount { get; set; }
    public Dictionary<int, int> StatusCounts { get; set; } = new();
    public Dictionary<int, int> PriorityCounts { get; set; } = new();

    /// <summary>Open (not Completed) requests that nobody is handling.</summary>
    public int UnassignedOpenCount { get; set; }

    /// <summary>When the numbers were computed (shows the age of the cached value).</summary>
    public DateTime GeneratedAt { get; set; }
}
