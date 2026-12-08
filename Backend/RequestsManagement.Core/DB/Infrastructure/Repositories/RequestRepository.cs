using Microsoft.EntityFrameworkCore;
using RequestsManagement.Core.Common.DTO;
using RequestsManagement.Core.Common.DbEntities;
using RequestsManagement.Core.Common.Extensions;
using RequestsManagement.Core.DB.Infrastructure.IRepositories;

namespace RequestsManagement.Core.DB.Infrastructure.Repositories;

/// <summary>
/// Repository for managing Request entities in the database.
/// All filtering, sorting, paging and aggregation is translated to SQL - nothing is loaded
/// into memory beyond the requested page.
/// </summary>
public class RequestRepository : BaseRepository<Request>, IRequestRepository
{
    public RequestRepository(AppDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Retrieves a paginated list of requests with optional search, filtering, and sorting.
    /// Produces: SELECT COUNT(*) ... WHERE ... ; SELECT ... WHERE ... ORDER BY ... OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
    /// </summary>
    public async Task<PaginatedResult> GetAllAsync(GetRequestsRequest searchParams, CancellationToken cancellationToken = default)
    {
        IQueryable<Request> query = _dbSet.AsNoTracking();

        // CreatedTo is a date: include the whole day (CreatedAt < CreatedTo + 1 day).
        DateTime? createdFrom = searchParams.CreatedFrom?.Date;
        DateTime? createdToExclusive = searchParams.CreatedTo?.Date.AddDays(1);

        query = query
            .WhereIf(!string.IsNullOrWhiteSpace(searchParams.SearchTerm), r =>
                EF.Functions.Like(r.Title, $"%{searchParams.SearchTerm}%") ||
                EF.Functions.Like(r.OrganizationName, $"%{searchParams.SearchTerm}%"))
            .WhereIf(searchParams.Status.HasValue, r => r.Status == (RequestStatus)searchParams.Status!.Value)
            .WhereIf(searchParams.Priority.HasValue, r => r.Priority == (RequestPriority)searchParams.Priority!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(searchParams.OrganizationName), r => r.OrganizationName == searchParams.OrganizationName)
            .WhereIf(!string.IsNullOrWhiteSpace(searchParams.AssignedTo), r => r.AssignedTo == searchParams.AssignedTo)
            .WhereIf(createdFrom.HasValue, r => r.CreatedAt >= createdFrom!.Value)
            .WhereIf(createdToExclusive.HasValue, r => r.CreatedAt < createdToExclusive!.Value);

        // Get total count before pagination
        int totalCount = await query.CountAsync(cancellationToken);

        int skip = (searchParams.PageNumber - 1) * searchParams.PageSize;

        List<Request> items = await ApplySorting(query, searchParams.SortBy, searchParams.SortDescending)
            .Skip(skip)
            .Take(searchParams.PageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult
        {
            Items = items,
            TotalCount = totalCount
        };
    }

    /// <summary>
    /// Applies sorting based on field name and direction.
    /// Id is added as a unique tie-breaker - most sort keys (status, priority, organization)
    /// have many equal values, and without it rows could repeat or disappear between pages.
    /// </summary>
    private static IOrderedQueryable<Request> ApplySorting(IQueryable<Request> query, string? sortField, bool descending)
    {
        IOrderedQueryable<Request> ordered = (sortField?.ToLowerInvariant()) switch
        {
            "id" => query.OrderByCustom(r => r.Id, descending),
            "title" => query.OrderByCustom(r => r.Title, descending),
            "organizationname" => query.OrderByCustom(r => r.OrganizationName, descending),
            "status" => query.OrderByCustom(r => r.Status, descending),
            "priority" => query.OrderByCustom(r => r.Priority, descending),
            "assignedto" => query.OrderByCustom(r => r.AssignedTo, descending),
            "updatedat" => query.OrderByCustom(r => r.UpdatedAt, descending),
            _ => query.OrderByCustom(r => r.CreatedAt, descending)
        };

        return descending ? ordered.ThenByDescending(r => r.Id) : ordered.ThenBy(r => r.Id);
    }

    /// <inheritdoc />
    public Task<Request?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _dbSet.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Request?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default) =>
        _dbSet.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<List<Request>> GetManyForUpdateAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        _dbSet.Where(r => ids.Contains(r.Id)).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<bool> TrySaveStatusChangeAsync(
        Request request, byte[] expectedRowVersion, RequestStatusHistory history, CancellationToken cancellationToken = default)
    {
        var entry = _context.Entry(request);

        // Use the version the CLIENT read as the concurrency token, not the one we just loaded.
        // EF generates: UPDATE Requests SET ... WHERE Id = @id AND RowVersion = @expected
        entry.Property(r => r.RowVersion).OriginalValue = expectedRowVersion;

        _context.RequestStatusHistory.Add(history);

        try
        {
            // One SaveChanges = one transaction: the status change and its audit row are saved together.
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // The transaction was rolled back. Discard the pending changes so they are not retried
            // by a later SaveChanges on the same context (relevant for bulk updates).
            _context.Entry(history).State = EntityState.Detached;
            entry.State = EntityState.Detached;
            return false;
        }
    }

    /// <inheritdoc />
    public Task<List<RequestStatusHistory>> GetStatusHistoryAsync(int requestId, CancellationToken cancellationToken = default) =>
        _context.RequestStatusHistory
            .AsNoTracking()
            .Where(h => h.RequestId == requestId)
            .OrderByDescending(h => h.ChangedAt)
            .ThenByDescending(h => h.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default) =>
        _dbSet.AnyAsync(r => r.Id == id, cancellationToken);

    /// <summary>
    /// Retrieves aggregated statistics. All counting is done by SQL Server (GROUP BY / COUNT).
    /// </summary>
    public async Task<AggregationDto> GetAggregationsAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<int, int> statusCounts = await _dbSet
            .GroupBy(r => (int)r.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        Dictionary<int, int> priorityCounts = await _dbSet
            .GroupBy(r => (int)r.Priority)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        int unassignedOpenCount = await _dbSet
            .CountAsync(r => r.AssignedTo == null && r.Status != RequestStatus.Completed, cancellationToken);

        return new AggregationDto
        {
            TotalCount = statusCounts.Values.Sum(),
            StatusCounts = statusCounts,
            PriorityCounts = priorityCounts,
            UnassignedOpenCount = unassignedOpenCount,
            GeneratedAt = DateTime.UtcNow
        };
    }

    /// <inheritdoc />
    public async Task<FilterOptionsDto> GetFilterOptionsAsync(CancellationToken cancellationToken = default)
    {
        List<string> organizations = await _dbSet
            .Select(r => r.OrganizationName)
            .Distinct()
            .OrderBy(n => n)
            .ToListAsync(cancellationToken);

        List<string> assignees = await _dbSet
            .Where(r => r.AssignedTo != null)
            .Select(r => r.AssignedTo!)
            .Distinct()
            .OrderBy(n => n)
            .ToListAsync(cancellationToken);

        return new FilterOptionsDto { Organizations = organizations, Assignees = assignees };
    }
}
