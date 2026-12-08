using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using RequestsManagement.Core.Common.Constants;
using RequestsManagement.Core.Common.DbEntities;
using RequestsManagement.Core.Common.Domain;
using RequestsManagement.Core.Common.DTO;
using RequestsManagement.Core.DB.Infrastructure;
using RequestsManagement.Core.DB.Infrastructure.IRepositories;
using RequestsManagement.Core.Services.Caching;
using RequestsManagement.Core.Services.IServices;

namespace RequestsManagement.Core.Services.Services;

/// <summary>
/// Service for managing requests business logic.
/// </summary>
public class RequestService : IRequestService
{
    private const string FilterOptionsCacheKey = "requests:filter-options";
    private static readonly TimeSpan FilterOptionsExpiration = TimeSpan.FromMinutes(10);

    private readonly IRequestRepository _repository;
    private readonly IMapper _mapper;
    private readonly AggregationsCache _aggregationsCache;
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<RequestService> _logger;

    public RequestService(
        IRequestRepository repository,
        IMapper mapper,
        AggregationsCache aggregationsCache,
        IMemoryCache memoryCache,
        ILogger<RequestService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _aggregationsCache = aggregationsCache;
        _memoryCache = memoryCache;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<GetRequestsResponse> GetRequestsAsync(GetRequestsRequest request, CancellationToken cancellationToken = default)
    {
        PaginatedResult result = await _repository.GetAllAsync(request, cancellationToken);

        int totalPages = result.TotalCount > 0
            ? (int)Math.Ceiling(result.TotalCount / (double)request.PageSize)
            : 0;

        return new GetRequestsResponse
        {
            Items = _mapper.Map<List<RequestDto>>(result.Items),
            TotalCount = result.TotalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalPages = totalPages
        };
    }

    /// <inheritdoc />
    public async Task<GetRequestByIdResponse> GetRequestByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        Request? entity = await _repository.GetByIdAsync(id, cancellationToken);

        if (entity == null)
        {
            return new GetRequestByIdResponse
            {
                Success = false,
                Message = string.Format(ErrorMessages.RequestNotFound, id)
            };
        }

        return new GetRequestByIdResponse
        {
            Success = true,
            Data = _mapper.Map<RequestDto>(entity)
        };
    }

    /// <inheritdoc />
    public async Task<UpdateStatusResponse> UpdateStatusAsync(
        int id, UpdateStatusRequest request, string changedBy, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(typeof(RequestStatus), request.Status))
            return UpdateFailure(ErrorCode.ValidationError, string.Format(ErrorMessages.InvalidStatus, request.Status));

        if (!TryParseRowVersion(request.RowVersion, out byte[] expectedVersion))
            return UpdateFailure(ErrorCode.ValidationError, ErrorMessages.InvalidRowVersion);

        Request? entity = await _repository.GetForUpdateAsync(id, cancellationToken);
        if (entity == null)
            return UpdateFailure(ErrorCode.NotFound, string.Format(ErrorMessages.RequestNotFound, id));

        ItemOutcome outcome = await ApplyStatusChangeAsync(entity, (RequestStatus)request.Status, expectedVersion, changedBy, cancellationToken);

        if (outcome.ErrorCode != ErrorCode.None)
            return UpdateFailure(outcome.ErrorCode, outcome.Message!);

        _aggregationsCache.Invalidate();

        return new UpdateStatusResponse
        {
            Success = true,
            Message = ErrorMessages.StatusUpdated,
            Data = _mapper.Map<RequestDto>(entity)
        };
    }

    /// <inheritdoc />
    /// <remarks>
    /// Partial Success: each item is checked and saved in its own transaction (status + audit row).
    /// A missing id, a stale RowVersion or a forbidden transition fails only that item.
    /// All requests are loaded in a single query (WHERE Id IN (...)).
    /// </remarks>
    public async Task<BulkUpdateStatusResponse> BulkUpdateStatusAsync(
        BulkUpdateStatusRequest request, string changedBy, CancellationToken cancellationToken = default)
    {
        var newStatus = (RequestStatus)request.Status;
        var ids = request.Items.Select(i => i.Id).ToList();

        Dictionary<int, Request> entities = (await _repository.GetManyForUpdateAsync(ids, cancellationToken))
            .ToDictionary(r => r.Id);

        var results = new List<BulkUpdateItemResult>(request.Items.Count);

        foreach (BulkUpdateStatusItem item in request.Items)
        {
            if (!entities.TryGetValue(item.Id, out Request? entity))
            {
                results.Add(ItemFailure(item.Id, ErrorCode.NotFound, string.Format(ErrorMessages.RequestNotFound, item.Id)));
                continue;
            }

            if (!TryParseRowVersion(item.RowVersion, out byte[] expectedVersion))
            {
                results.Add(ItemFailure(item.Id, ErrorCode.ValidationError, ErrorMessages.InvalidRowVersion));
                continue;
            }

            ItemOutcome outcome = await ApplyStatusChangeAsync(entity, newStatus, expectedVersion, changedBy, cancellationToken);

            results.Add(outcome.ErrorCode == ErrorCode.None
                ? new BulkUpdateItemResult { Id = item.Id, Success = true, Data = _mapper.Map<RequestDto>(entity) }
                : ItemFailure(item.Id, outcome.ErrorCode, outcome.Message));
        }

        int succeeded = results.Count(r => r.Success);
        if (succeeded > 0)
            _aggregationsCache.Invalidate();

        _logger.LogInformation("Bulk status update to {NewStatus}: {Succeeded}/{Total} succeeded",
            newStatus, succeeded, results.Count);

        return new BulkUpdateStatusResponse
        {
            Total = results.Count,
            Succeeded = succeeded,
            Failed = results.Count - succeeded,
            Results = results
        };
    }

    /// <inheritdoc />
    public async Task<GetStatusHistoryResponse> GetStatusHistoryAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await _repository.ExistsAsync(id, cancellationToken))
        {
            return new GetStatusHistoryResponse
            {
                Success = false,
                Message = string.Format(ErrorMessages.RequestNotFound, id)
            };
        }

        List<RequestStatusHistory> history = await _repository.GetStatusHistoryAsync(id, cancellationToken);

        return new GetStatusHistoryResponse
        {
            Success = true,
            Data = _mapper.Map<List<StatusHistoryDto>>(history)
        };
    }

    /// <inheritdoc />
    public Task<AggregationDto> GetAggregationsAsync(CancellationToken cancellationToken = default) =>
        _aggregationsCache.GetOrCreateAsync(() => _repository.GetAggregationsAsync(cancellationToken));

    /// <inheritdoc />
    /// <remarks>
    /// Organizations / handlers are not changed through this API, so expiration alone keeps them fresh enough.
    /// </remarks>
    public async Task<FilterOptionsDto> GetFilterOptionsAsync(CancellationToken cancellationToken = default)
    {
        if (_memoryCache.TryGetValue(FilterOptionsCacheKey, out FilterOptionsDto? cached) && cached is not null)
            return cached;

        FilterOptionsDto options = await _repository.GetFilterOptionsAsync(cancellationToken);
        _memoryCache.Set(FilterOptionsCacheKey, options, FilterOptionsExpiration);
        return options;
    }

    /// <summary>
    /// Shared by single and bulk update: concurrency check, transition rule, UpdatedAt, audit row, save.
    /// </summary>
    private async Task<ItemOutcome> ApplyStatusChangeAsync(
        Request entity, RequestStatus newStatus, byte[] expectedVersion, string changedBy, CancellationToken cancellationToken)
    {
        // Fast path: the client already holds an old version - no point in trying to save.
        if (!entity.RowVersion.SequenceEqual(expectedVersion))
        {
            _logger.LogWarning("Concurrency conflict on request {RequestId} (stale RowVersion)", entity.Id);
            return new ItemOutcome(ErrorCode.ConcurrencyConflict, ErrorMessages.ConcurrencyConflict);
        }

        RequestStatus previousStatus = entity.Status;
        if (!StatusTransitions.IsAllowed(previousStatus, newStatus))
        {
            string allowed = string.Join(", ", StatusTransitions.GetAllowedNext(previousStatus));
            return new ItemOutcome(ErrorCode.InvalidTransition,
                string.Format(ErrorMessages.InvalidTransition, previousStatus, newStatus, allowed));
        }

        DateTime now = DateTime.UtcNow;
        entity.Status = newStatus;
        entity.UpdatedAt = now;

        var history = new RequestStatusHistory
        {
            RequestId = entity.Id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedAt = now,
            ChangedBy = changedBy
        };

        // The database is the final judge: the UPDATE is conditioned on the expected RowVersion,
        // so if someone saved between our read and this write, 0 rows are affected -> conflict.
        if (!await _repository.TrySaveStatusChangeAsync(entity, expectedVersion, history, cancellationToken))
        {
            _logger.LogWarning("Concurrency conflict on request {RequestId} (changed while saving)", entity.Id);
            return new ItemOutcome(ErrorCode.ConcurrencyConflict, ErrorMessages.ConcurrencyConflict);
        }

        _logger.LogInformation("Request {RequestId} status changed {PreviousStatus} -> {NewStatus}",
            entity.Id, previousStatus, newStatus);

        return new ItemOutcome(ErrorCode.None, null);
    }

    private static bool TryParseRowVersion(string? value, out byte[] rowVersion)
    {
        rowVersion = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(value);
            return rowVersion.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static UpdateStatusResponse UpdateFailure(ErrorCode code, string message) =>
        new() { Success = false, ErrorCode = code, Message = message };

    private static BulkUpdateItemResult ItemFailure(int id, ErrorCode code, string? message) =>
        new() { Id = id, Success = false, ErrorCode = code, Message = message };

    private readonly record struct ItemOutcome(ErrorCode ErrorCode, string? Message);
}
