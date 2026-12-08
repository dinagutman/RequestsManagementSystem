using Microsoft.AspNetCore.Mvc;
using RequestsManagement.Core.Common.DTO;

namespace RequestsManagement.Api.Endpoints.Queries;

/// <summary>
/// Query parameters record for GET endpoint - binds from query string.
/// A value that cannot be parsed (e.g. status=abc, createdFrom=xyz) is rejected by the framework with 400.
/// Converts implicitly to GetRequestsRequest DTO.
/// </summary>
public record GetRequestsQuery(
    [FromQuery] int PageNumber = 1,
    [FromQuery] int PageSize = 20,
    [FromQuery] string? SearchTerm = null,
    [FromQuery] int? Status = null,
    [FromQuery] int? Priority = null,
    [FromQuery] string? OrganizationName = null,
    [FromQuery] string? AssignedTo = null,
    [FromQuery] DateTime? CreatedFrom = null,
    [FromQuery] DateTime? CreatedTo = null,
    [FromQuery] string SortBy = "createdAt",
    [FromQuery] bool SortDescending = true)
{
    public static implicit operator GetRequestsRequest(GetRequestsQuery q) => new()
    {
        PageNumber = q.PageNumber,
        PageSize = q.PageSize,
        SearchTerm = q.SearchTerm?.Trim(),
        Status = q.Status,
        Priority = q.Priority,
        OrganizationName = q.OrganizationName?.Trim(),
        AssignedTo = q.AssignedTo?.Trim(),
        CreatedFrom = q.CreatedFrom,
        CreatedTo = q.CreatedTo,
        SortBy = q.SortBy,
        SortDescending = q.SortDescending
    };
}
