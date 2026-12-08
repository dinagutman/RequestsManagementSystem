using RequestsManagement.Core.Common.DTO;
using RequestsManagement.Core.Common.DbEntities;

namespace RequestsManagement.Core.DB.Infrastructure.IRepositories;

/// <summary>
/// Repository interface for Request entity operations.
/// </summary>
public interface IRequestRepository
{
    Task<PaginatedResult> GetAllAsync(GetRequestsRequest searchParams, CancellationToken cancellationToken = default);

    /// <summary>Read-only fetch (no tracking).</summary>
    Task<Request?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Tracked fetch for update.</summary>
    Task<Request?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Tracked fetch of several requests in one query (bulk update).</summary>
    Task<List<Request>> GetManyForUpdateAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a status change together with its audit row in one transaction.
    /// The UPDATE is conditioned on <paramref name="expectedRowVersion"/> (the version the client read),
    /// so a concurrent change makes it affect 0 rows.
    /// Returns false on a concurrency conflict (nothing is saved in that case).
    /// </summary>
    Task<bool> TrySaveStatusChangeAsync(Request request, byte[] expectedRowVersion, RequestStatusHistory history, CancellationToken cancellationToken = default);

    Task<List<RequestStatusHistory>> GetStatusHistoryAsync(int requestId, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    Task<AggregationDto> GetAggregationsAsync(CancellationToken cancellationToken = default);

    Task<FilterOptionsDto> GetFilterOptionsAsync(CancellationToken cancellationToken = default);
}
