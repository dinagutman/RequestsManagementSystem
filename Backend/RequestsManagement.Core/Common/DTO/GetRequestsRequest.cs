namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// Request DTO for getting paginated requests with filtering and sorting.
/// Validated by <see cref="Validation.RequestValidators.Validate(GetRequestsRequest)"/> before use.
/// </summary>
public class GetRequestsRequest
{
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;

    public static readonly IReadOnlyList<string> SortableFields =
        ["id", "title", "organizationName", "status", "priority", "assignedTo", "createdAt", "updatedAt"];

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    /// <summary>Free text - "contains" match on Title and OrganizationName.</summary>
    public string? SearchTerm { get; set; }

    public int? Status { get; set; }

    public int? Priority { get; set; }

    /// <summary>Exact organization name.</summary>
    public string? OrganizationName { get; set; }

    /// <summary>Exact handler name.</summary>
    public string? AssignedTo { get; set; }

    /// <summary>Inclusive lower bound on CreatedAt (UTC date).</summary>
    public DateTime? CreatedFrom { get; set; }

    /// <summary>Inclusive upper bound on CreatedAt (UTC date - the whole day is included).</summary>
    public DateTime? CreatedTo { get; set; }

    public string SortBy { get; set; } = "createdAt";

    public bool SortDescending { get; set; } = true;
}
