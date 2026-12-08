using FluentAssertions;
using Xunit;
using RequestsManagement.Core.Common.DTO;
using RequestsManagement.Core.Common.Validation;

namespace RequestsManagement.Tests.Validation;

public class RequestValidatorsTests
{
    [Fact]
    public void Validate_DefaultQuery_IsValid()
    {
        RequestValidators.Validate(new GetRequestsRequest()).Should().BeNull();
    }

    [Theory]
    [InlineData(0, 20, null, "createdAt", "PageNumber")]
    [InlineData(1, 0, null, "createdAt", "PageSize")]
    [InlineData(1, 101, null, "createdAt", "PageSize")]
    [InlineData(1, 20, 7, "createdAt", "Status")]
    [InlineData(1, 20, null, "rowVersion", "SortBy")]
    public void Validate_InvalidQuery_ReturnsErrorForField(int page, int size, int? status, string sortBy, string field)
    {
        var errors = RequestValidators.Validate(new GetRequestsRequest
        {
            PageNumber = page, PageSize = size, Status = status, SortBy = sortBy
        });

        errors.Should().NotBeNull().And.ContainKey(field);
    }

    [Fact]
    public void Validate_DateRangeReversed_IsInvalid()
    {
        var errors = RequestValidators.Validate(new GetRequestsRequest
        {
            CreatedFrom = new DateTime(2026, 2, 1),
            CreatedTo = new DateTime(2026, 1, 1)
        });

        errors.Should().ContainKey(nameof(GetRequestsRequest.CreatedFrom));
    }

    [Fact]
    public void Validate_Bulk_MoreThan100OrDuplicates_IsInvalid()
    {
        var tooMany = new BulkUpdateStatusRequest
        {
            Status = 1,
            Items = Enumerable.Range(1, 101).Select(i => new BulkUpdateStatusItem { Id = i, RowVersion = "x" }).ToList()
        };
        var duplicates = new BulkUpdateStatusRequest
        {
            Status = 1,
            Items = { new() { Id = 5, RowVersion = "x" }, new() { Id = 5, RowVersion = "x" } }
        };

        RequestValidators.Validate(tooMany).Should().ContainKey("Items");
        RequestValidators.Validate(duplicates).Should().ContainKey("Items");
    }
}
