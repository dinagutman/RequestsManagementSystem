using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using RequestsManagement.Core.Common.DbEntities;
using RequestsManagement.Core.Common.DTO;

namespace RequestsManagement.Tests.Integration;

/// <summary>
/// End-to-end tests: HTTP -> endpoint -> service -> EF Core -> SQL Server.
/// </summary>
[Collection(ApiCollection.Name)]
public class RequestsApiTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public RequestsApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<RequestDto> GetAnyRequestAsync(RequestStatus status)
    {
        var page = await _client.GetFromJsonAsync<GetRequestsResponse>($"/api/requests?pageSize=1&status={(int)status}&sortBy=id&sortDescending=false");
        return page!.Items.Single();
    }

    private Task<HttpResponseMessage> PatchStatusAsync(int id, RequestStatus status, string rowVersion, string user = "integration")
    {
        var message = new HttpRequestMessage(HttpMethod.Patch, $"/api/requests/{id}/status")
        {
            Content = JsonContent.Create(new { status = (int)status, rowVersion })
        };
        message.Headers.Add("X-User-Name", user);
        return _client.SendAsync(message);
    }

    [Fact]
    public async Task GetRequests_CombinedFilterSortAndPaging_IsDoneInDatabase()
    {
        // Pick a real organization + priority from the seeded data.
        var options = await _client.GetFromJsonAsync<FilterOptionsDto>("/api/requests/filter-options");
        string organization = options!.Organizations.First();

        var response = await _client.GetFromJsonAsync<GetRequestsResponse>(
            $"/api/requests?organizationName={Uri.EscapeDataString(organization)}&priority=2&pageSize=5&sortBy=title&sortDescending=false");

        int expectedTotal = await _factory.WithDbAsync(db =>
            db.Requests.CountAsync(r => r.OrganizationName == organization && r.Priority == RequestPriority.High));

        response!.TotalCount.Should().Be(expectedTotal);
        response.Items.Should().HaveCountLessThanOrEqualTo(5);
        response.Items.Should().OnlyContain(r => r.OrganizationName == organization && r.Priority == (int)RequestPriority.High);
        response.Items.Select(r => r.Title).Should().BeInAscendingOrder(StringComparer.Ordinal.WithCollation());
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("status=9")]
    [InlineData("sortBy=rowVersion")]
    [InlineData("createdFrom=2026-02-01&createdTo=2026-01-01")]
    [InlineData("status=abc")]
    public async Task GetRequests_InvalidParameters_Returns400ProblemDetails(string query)
    {
        var response = await _client.GetAsync($"/api/requests?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task UpdateStatus_ConcurrentUpdatesWithSameRowVersion_OnlyOneSucceeds_OtherGets409()
    {
        RequestDto request = await GetAnyRequestAsync(RequestStatus.New);

        // Two users read the same version and save at the same time.
        HttpResponseMessage[] responses = await Task.WhenAll(
            PatchStatusAsync(request.Id, RequestStatus.InProgress, request.RowVersion, "user-a"),
            PatchStatusAsync(request.Id, RequestStatus.Waiting, request.RowVersion, "user-b"));

        responses.Select(r => r.StatusCode).Should().BeEquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict });

        // No lost update: exactly one change and one audit row exist, and they agree.
        var (saved, history) = await _factory.WithDbAsync(async db => (
            await db.Requests.AsNoTracking().SingleAsync(r => r.Id == request.Id),
            await db.RequestStatusHistory.AsNoTracking().Where(h => h.RequestId == request.Id).ToListAsync()));

        history.Should().ContainSingle();
        history[0].PreviousStatus.Should().Be(RequestStatus.New);
        history[0].NewStatus.Should().Be(saved.Status);
        Convert.ToBase64String(saved.RowVersion).Should().NotBe(request.RowVersion);
        saved.UpdatedAt.Should().BeAfter(request.UpdatedAt);
    }

    [Fact]
    public async Task UpdateStatus_ThenHistoryEndpoint_ReturnsAuditWithChangedBy()
    {
        RequestDto request = await GetAnyRequestAsync(RequestStatus.Waiting);

        var update = await PatchStatusAsync(request.Id, RequestStatus.Completed, request.RowVersion, "dana");
        update.StatusCode.Should().Be(HttpStatusCode.OK);

        var history = await _client.GetFromJsonAsync<GetStatusHistoryResponse>($"/api/requests/{request.Id}/history");

        history!.Data.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            RequestId = request.Id,
            PreviousStatus = (int)RequestStatus.Waiting,
            NewStatus = (int)RequestStatus.Completed,
            ChangedBy = "dana"
        });
    }

    [Fact]
    public async Task UpdateStatus_ErrorCases_ReturnCorrectHttpCodes()
    {
        RequestDto request = await GetAnyRequestAsync(RequestStatus.Completed);

        (await PatchStatusAsync(int.MaxValue, RequestStatus.InProgress, request.RowVersion)).StatusCode
            .Should().Be(HttpStatusCode.NotFound);

        (await PatchStatusAsync(request.Id, RequestStatus.New, request.RowVersion)).StatusCode
            .Should().Be(HttpStatusCode.BadRequest, "Completed -> New is not an allowed transition");

        var malformed = await _client.PatchAsync($"/api/requests/{request.Id}/status",
            new StringContent("{\"status\": \"x\"", System.Text.Encoding.UTF8, "application/json"));
        malformed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task BulkUpdate_PartialSuccess_ReportsEachItem_AndRefreshesAggregations()
    {
        var before = await _client.GetFromJsonAsync<AggregationDto>("/api/requests/aggregations");

        var page = await _client.GetFromJsonAsync<GetRequestsResponse>("/api/requests?pageSize=3&status=1&sortBy=id&sortDescending=true");
        var items = page!.Items;

        var body = new
        {
            status = (int)RequestStatus.Waiting,
            items = new object[]
            {
                new { id = items[0].Id, rowVersion = items[0].RowVersion },
                new { id = items[1].Id, rowVersion = items[1].RowVersion },
                new { id = items[2].Id, rowVersion = "AAAAAAAAAAE=" },   // stale
                new { id = int.MaxValue, rowVersion = "AAAAAAAAAAE=" }    // not found
            }
        };

        var response = await _client.PatchAsJsonAsync("/api/requests/status", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<BulkUpdateStatusResponse>();

        result!.Succeeded.Should().Be(2);
        result.Results.Single(r => r.Id == items[2].Id).ErrorCode.Should().Be(ErrorCode.ConcurrencyConflict);
        result.Results.Single(r => r.Id == int.MaxValue).ErrorCode.Should().Be(ErrorCode.NotFound);

        // The cached aggregations were invalidated by the update.
        var after = await _client.GetFromJsonAsync<AggregationDto>("/api/requests/aggregations");
        after!.StatusCounts[(int)RequestStatus.Waiting].Should().Be(before!.StatusCounts[(int)RequestStatus.Waiting] + 2);
    }

    [Fact]
    public async Task BulkUpdate_MoreThan100Items_Returns400()
    {
        var body = new
        {
            status = 1,
            items = Enumerable.Range(1, 101).Select(i => new { id = i, rowVersion = "AAAAAAAAAAE=" })
        };

        var response = await _client.PatchAsJsonAsync("/api/requests/status", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

internal static class ComparerExtensions
{
    /// <summary>SQL Server sorts with the database collation; compare the same way (culture-aware, case-insensitive).</summary>
    public static IComparer<string> WithCollation(this StringComparer _) => StringComparer.Create(System.Globalization.CultureInfo.InvariantCulture, ignoreCase: true);
}
