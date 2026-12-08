using Microsoft.AspNetCore.Mvc;
using RequestsManagement.Api.Endpoints.Queries;
using RequestsManagement.Core.Common.DTO;
using RequestsManagement.Core.Common.Validation;
using RequestsManagement.Core.Services.IServices;

namespace RequestsManagement.Api.Endpoints;

public static class RequestEndpoints
{
    public static void MapRequestEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/requests")
            .WithTags("Requests")
            .WithOpenApi();

        group.MapGet("/", GetAll)
            .WithName("GetAllRequests")
            .WithSummary("Gets paginated requests with filtering, sorting, and search")
            .Produces<GetRequestsResponse>()
            .ProducesValidationProblem();

        group.MapGet("/{id:int}", GetById)
            .WithName("GetRequestById")
            .WithSummary("Gets a single request by ID")
            .Produces<GetRequestByIdResponse>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:int}/status", UpdateStatus)
            .WithName("UpdateRequestStatus")
            .WithSummary("Updates the status of a request with optimistic concurrency check")
            .Produces<UpdateStatusResponse>()
            .Produces<UpdateStatusResponse>(StatusCodes.Status400BadRequest)
            .Produces<UpdateStatusResponse>(StatusCodes.Status404NotFound)
            .Produces<UpdateStatusResponse>(StatusCodes.Status409Conflict);

        group.MapPatch("/status", BulkUpdateStatus)
            .WithName("BulkUpdateRequestStatus")
            .WithSummary("Updates the status of up to 100 requests (partial success - a result per item)")
            .Produces<BulkUpdateStatusResponse>()
            .ProducesValidationProblem();

        group.MapGet("/{id:int}/history", GetHistory)
            .WithName("GetRequestStatusHistory")
            .WithSummary("Gets the status change history (audit) of a request, newest first")
            .Produces<GetStatusHistoryResponse>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/aggregations", GetAggregations)
            .WithName("GetAggregations")
            .WithSummary("Gets aggregated statistics (cached, invalidated on every status change)")
            .Produces<AggregationDto>();

        group.MapGet("/filter-options", GetFilterOptions)
            .WithName("GetFilterOptions")
            .WithSummary("Gets distinct organizations and handlers for the filter drop-downs")
            .Produces<FilterOptionsDto>();
    }

    /// <summary>
    /// GET /api/requests?pageNumber=1&amp;pageSize=20&amp;status=1&amp;organizationName=...&amp;createdFrom=2026-01-01
    /// </summary>
    private static async Task<IResult> GetAll(
        [AsParameters] GetRequestsQuery query,
        IRequestService requestService,
        CancellationToken cancellationToken)
    {
        GetRequestsRequest request = query;

        var errors = RequestValidators.Validate(request);
        if (errors is not null)
            return Results.ValidationProblem(errors);

        var result = await requestService.GetRequestsAsync(request, cancellationToken);
        return Results.Ok(result);
    }

    /// <summary>
    /// GET /api/requests/{id}
    /// </summary>
    private static async Task<IResult> GetById(
        [FromRoute] int id,
        IRequestService requestService,
        CancellationToken cancellationToken)
    {
        var result = await requestService.GetRequestByIdAsync(id, cancellationToken);
        return result.Success ? Results.Ok(result) : Results.NotFound(result);
    }

    /// <summary>
    /// PATCH /api/requests/{id}/status
    /// Body: { "status": 1, "rowVersion": "..." }
    /// </summary>
    private static async Task<IResult> UpdateStatus(
        [FromRoute] int id,
        [FromBody] UpdateStatusRequest request,
        HttpContext httpContext,
        IRequestService requestService,
        CancellationToken cancellationToken)
    {
        var result = await requestService.UpdateStatusAsync(id, request, CurrentUser.GetName(httpContext), cancellationToken);

        if (!result.Success)
        {
            return result.ErrorCode switch
            {
                ErrorCode.NotFound => Results.NotFound(result),
                ErrorCode.ConcurrencyConflict => Results.Conflict(result),
                _ => Results.BadRequest(result)
            };
        }

        return Results.Ok(result);
    }

    /// <summary>
    /// PATCH /api/requests/status
    /// Body: { "status": 3, "items": [ { "id": 1, "rowVersion": "..." }, ... ] }
    /// Returns 200 with a result per item; 400 only when the request itself is invalid.
    /// </summary>
    private static async Task<IResult> BulkUpdateStatus(
        [FromBody] BulkUpdateStatusRequest request,
        HttpContext httpContext,
        IRequestService requestService,
        CancellationToken cancellationToken)
    {
        var errors = RequestValidators.Validate(request);
        if (errors is not null)
            return Results.ValidationProblem(errors);

        var result = await requestService.BulkUpdateStatusAsync(request, CurrentUser.GetName(httpContext), cancellationToken);
        return Results.Ok(result);
    }

    /// <summary>
    /// GET /api/requests/{id}/history
    /// </summary>
    private static async Task<IResult> GetHistory(
        [FromRoute] int id,
        IRequestService requestService,
        CancellationToken cancellationToken)
    {
        var result = await requestService.GetStatusHistoryAsync(id, cancellationToken);
        return result.Success ? Results.Ok(result) : Results.NotFound(result);
    }

    /// <summary>
    /// GET /api/requests/aggregations
    /// </summary>
    private static async Task<IResult> GetAggregations(IRequestService requestService, CancellationToken cancellationToken)
    {
        var result = await requestService.GetAggregationsAsync(cancellationToken);
        return Results.Ok(result);
    }

    /// <summary>
    /// GET /api/requests/filter-options
    /// </summary>
    private static async Task<IResult> GetFilterOptions(IRequestService requestService, CancellationToken cancellationToken)
    {
        var result = await requestService.GetFilterOptionsAsync(cancellationToken);
        return Results.Ok(result);
    }
}
