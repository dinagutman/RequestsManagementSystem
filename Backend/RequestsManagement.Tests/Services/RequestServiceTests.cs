using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;
using RequestsManagement.Core.Common.DbEntities;
using RequestsManagement.Core.Common.DTO;
using RequestsManagement.Core.DB.Infrastructure;
using RequestsManagement.Core.DB.Infrastructure.IRepositories;
using RequestsManagement.Core.Services.Caching;
using RequestsManagement.Core.Services.Mapping;
using RequestsManagement.Core.Services.Services;

namespace RequestsManagement.Tests.Services;

/// <summary>
/// Unit tests for RequestService (repository mocked).
/// Cover: status update rules, concurrency outcome, audit, bulk partial success and cache invalidation.
/// </summary>
public class RequestServiceTests
{
    private static readonly byte[] CurrentVersion = { 1, 2, 3, 4, 5, 6, 7, 8 };
    private static readonly byte[] StaleVersion = { 0, 0, 0, 0, 0, 0, 0, 1 };

    private readonly Mock<IRequestRepository> _mockRepository = new();
    private readonly RequestService _service;

    public RequestServiceTests()
    {
        IMapper mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()).CreateMapper();
        var memoryCache = new MemoryCache(new MemoryCacheOptions());

        _service = new RequestService(
            _mockRepository.Object,
            mapper,
            new AggregationsCache(memoryCache),
            memoryCache,
            NullLogger<RequestService>.Instance);
    }

    private static Request CreateRequest(int id, RequestStatus status) => new()
    {
        Id = id,
        Title = "Test Request",
        OrganizationName = "Test Org",
        Status = status,
        RowVersion = CurrentVersion,
        CreatedAt = DateTime.UtcNow.AddDays(-1),
        UpdatedAt = DateTime.UtcNow.AddDays(-1)
    };

    private static UpdateStatusRequest Update(RequestStatus status, byte[] version) =>
        new() { Status = (int)status, RowVersion = Convert.ToBase64String(version) };

    #region UpdateStatusAsync

    [Fact]
    public async Task UpdateStatusAsync_WithStaleRowVersion_ReturnsConflict_AndDoesNotSave()
    {
        _mockRepository.Setup(r => r.GetForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateRequest(1, RequestStatus.New));

        var result = await _service.UpdateStatusAsync(1, Update(RequestStatus.InProgress, StaleVersion), "user");

        result.Success.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCode.ConcurrencyConflict);
        _mockRepository.Verify(r => r.TrySaveStatusChangeAsync(
            It.IsAny<Request>(), It.IsAny<byte[]>(), It.IsAny<RequestStatusHistory>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenDatabaseDetectsConcurrentChange_ReturnsConflict()
    {
        // The RowVersion matched when read, but another user saved before us -> UPDATE affected 0 rows.
        _mockRepository.Setup(r => r.GetForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateRequest(1, RequestStatus.New));
        _mockRepository.Setup(r => r.TrySaveStatusChangeAsync(
                It.IsAny<Request>(), It.IsAny<byte[]>(), It.IsAny<RequestStatusHistory>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.UpdateStatusAsync(1, Update(RequestStatus.InProgress, CurrentVersion), "user");

        result.ErrorCode.Should().Be(ErrorCode.ConcurrencyConflict);
    }

    [Fact]
    public async Task UpdateStatusAsync_ValidChange_SavesStatusUpdatedAtAndAuditRow()
    {
        Request entity = CreateRequest(1, RequestStatus.New);
        DateTime previousUpdatedAt = entity.UpdatedAt;
        RequestStatusHistory? savedHistory = null;
        byte[]? usedVersion = null;

        _mockRepository.Setup(r => r.GetForUpdateAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(entity);
        _mockRepository.Setup(r => r.TrySaveStatusChangeAsync(
                It.IsAny<Request>(), It.IsAny<byte[]>(), It.IsAny<RequestStatusHistory>(), It.IsAny<CancellationToken>()))
            .Callback<Request, byte[], RequestStatusHistory, CancellationToken>((_, v, h, _) => { usedVersion = v; savedHistory = h; })
            .ReturnsAsync(true);

        var result = await _service.UpdateStatusAsync(1, Update(RequestStatus.InProgress, CurrentVersion), "dana");

        result.Success.Should().BeTrue();
        result.Data!.Status.Should().Be((int)RequestStatus.InProgress);
        entity.UpdatedAt.Should().BeAfter(previousUpdatedAt);
        usedVersion.Should().Equal(CurrentVersion, "the UPDATE must be conditioned on the version the client read");
        savedHistory.Should().BeEquivalentTo(new
        {
            RequestId = 1,
            PreviousStatus = RequestStatus.New,
            NewStatus = RequestStatus.InProgress,
            ChangedBy = "dana"
        });
    }

    [Theory]
    [InlineData(RequestStatus.New, RequestStatus.Completed)]
    [InlineData(RequestStatus.Completed, RequestStatus.New)]
    [InlineData(RequestStatus.InProgress, RequestStatus.InProgress)]
    public async Task UpdateStatusAsync_ForbiddenTransition_ReturnsInvalidTransition(RequestStatus from, RequestStatus to)
    {
        _mockRepository.Setup(r => r.GetForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateRequest(1, from));

        var result = await _service.UpdateStatusAsync(1, Update(to, CurrentVersion), "user");

        result.Success.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCode.InvalidTransition);
    }

    [Fact]
    public async Task UpdateStatusAsync_WithNonExistentId_ReturnsNotFound()
    {
        _mockRepository.Setup(r => r.GetForUpdateAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync((Request?)null);

        var result = await _service.UpdateStatusAsync(999, Update(RequestStatus.InProgress, CurrentVersion), "user");

        result.ErrorCode.Should().Be(ErrorCode.NotFound);
    }

    [Theory]
    [InlineData(99, "AQIDBAUGBwg=")]
    [InlineData(1, "not-valid-base64!!!")]
    [InlineData(1, "")]
    public async Task UpdateStatusAsync_WithInvalidInput_ReturnsValidationError(int status, string rowVersion)
    {
        var result = await _service.UpdateStatusAsync(1, new UpdateStatusRequest { Status = status, RowVersion = rowVersion }, "user");

        result.ErrorCode.Should().Be(ErrorCode.ValidationError);
        _mockRepository.Verify(r => r.GetForUpdateAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion

    #region BulkUpdateStatusAsync

    [Fact]
    public async Task BulkUpdateStatusAsync_ReturnsResultPerItem_PartialSuccess()
    {
        _mockRepository.Setup(r => r.GetManyForUpdateAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Request>
            {
                CreateRequest(1, RequestStatus.InProgress),
                CreateRequest(2, RequestStatus.InProgress),
                CreateRequest(3, RequestStatus.Completed)
            });
        _mockRepository.Setup(r => r.TrySaveStatusChangeAsync(
                It.IsAny<Request>(), It.IsAny<byte[]>(), It.IsAny<RequestStatusHistory>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new BulkUpdateStatusRequest
        {
            Status = (int)RequestStatus.Waiting,
            Items =
            {
                new() { Id = 1, RowVersion = Convert.ToBase64String(CurrentVersion) }, // ok
                new() { Id = 2, RowVersion = Convert.ToBase64String(StaleVersion) },   // conflict
                new() { Id = 3, RowVersion = Convert.ToBase64String(CurrentVersion) }, // Completed -> Waiting not allowed
                new() { Id = 4, RowVersion = Convert.ToBase64String(CurrentVersion) }  // not found
            }
        };

        var result = await _service.BulkUpdateStatusAsync(request, "user");

        result.Total.Should().Be(4);
        result.Succeeded.Should().Be(1);
        result.Failed.Should().Be(3);
        result.Results.Select(r => (r.Id, r.ErrorCode)).Should().Equal(
            (1, ErrorCode.None),
            (2, ErrorCode.ConcurrencyConflict),
            (3, ErrorCode.InvalidTransition),
            (4, ErrorCode.NotFound));
    }

    #endregion

    #region Aggregations cache

    [Fact]
    public async Task GetAggregationsAsync_IsCached_AndInvalidatedAfterStatusChange()
    {
        _mockRepository.Setup(r => r.GetAggregationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new AggregationDto { TotalCount = 10, GeneratedAt = DateTime.UtcNow });
        _mockRepository.Setup(r => r.GetForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateRequest(1, RequestStatus.New));
        _mockRepository.Setup(r => r.TrySaveStatusChangeAsync(
                It.IsAny<Request>(), It.IsAny<byte[]>(), It.IsAny<RequestStatusHistory>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _service.GetAggregationsAsync();
        await _service.GetAggregationsAsync();
        _mockRepository.Verify(r => r.GetAggregationsAsync(It.IsAny<CancellationToken>()), Times.Once, "second read is served from cache");

        await _service.UpdateStatusAsync(1, Update(RequestStatus.InProgress, CurrentVersion), "user");
        await _service.GetAggregationsAsync();

        _mockRepository.Verify(r => r.GetAggregationsAsync(It.IsAny<CancellationToken>()), Times.Exactly(2), "a status change invalidates the cache");
    }

    #endregion

    #region GetRequestsAsync / GetRequestByIdAsync

    [Fact]
    public async Task GetRequestsAsync_CalculatesTotalPagesCorrectly()
    {
        _mockRepository.Setup(r => r.GetAllAsync(It.IsAny<GetRequestsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult { Items = new List<Request>(), TotalCount = 95 });

        var result = await _service.GetRequestsAsync(new GetRequestsRequest { PageNumber = 1, PageSize = 20 });

        result.TotalPages.Should().Be(5); // 95/20 = 4.75, ceiling = 5
    }

    [Fact]
    public async Task GetRequestByIdAsync_WithExistingId_ReturnsDtoWithAllowedNextStatuses()
    {
        _mockRepository.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateRequest(1, RequestStatus.Completed));

        var result = await _service.GetRequestByIdAsync(1);

        result.Success.Should().BeTrue();
        result.Data!.RowVersion.Should().Be(Convert.ToBase64String(CurrentVersion));
        result.Data.AllowedNextStatuses.Should().Equal((int)RequestStatus.InProgress);
    }

    [Fact]
    public async Task GetRequestByIdAsync_WithNonExistentId_ReturnsNotFound()
    {
        _mockRepository.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync((Request?)null);

        var result = await _service.GetRequestByIdAsync(999);

        result.Success.Should().BeFalse();
        result.Data.Should().BeNull();
    }

    #endregion
}
