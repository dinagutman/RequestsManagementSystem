using RequestsManagement.Core.Common.DTO;

namespace RequestsManagement.Core.Services.IServices;

/// <summary>
/// Service interface for request business logic.
/// </summary>
public interface IRequestService
{
    /// <summary>Expects a request that already passed <c>RequestValidators.Validate</c>.</summary>
    Task<GetRequestsResponse> GetRequestsAsync(GetRequestsRequest request, CancellationToken cancellationToken = default);

    Task<GetRequestByIdResponse> GetRequestByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<UpdateStatusResponse> UpdateStatusAsync(int id, UpdateStatusRequest request, string changedBy, CancellationToken cancellationToken = default);

    /// <summary>Partial success - every item gets its own result. Expects a validated request.</summary>
    Task<BulkUpdateStatusResponse> BulkUpdateStatusAsync(BulkUpdateStatusRequest request, string changedBy, CancellationToken cancellationToken = default);

    Task<GetStatusHistoryResponse> GetStatusHistoryAsync(int id, CancellationToken cancellationToken = default);

    Task<AggregationDto> GetAggregationsAsync(CancellationToken cancellationToken = default);

    Task<FilterOptionsDto> GetFilterOptionsAsync(CancellationToken cancellationToken = default);
}
