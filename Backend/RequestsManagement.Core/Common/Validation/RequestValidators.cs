using RequestsManagement.Core.Common.DbEntities;
using RequestsManagement.Core.Common.DTO;

namespace RequestsManagement.Core.Common.Validation;

/// <summary>
/// Validation of incoming API contracts. Returns field errors in the shape used by
/// ValidationProblemDetails (field -> messages), or null when the input is valid.
/// </summary>
public static class RequestValidators
{
    public static Dictionary<string, string[]>? Validate(GetRequestsRequest q)
    {
        var errors = new Dictionary<string, List<string>>();

        if (q.PageNumber < 1)
            Add(errors, nameof(q.PageNumber), "PageNumber must be 1 or greater.");

        if (q.PageSize < 1 || q.PageSize > GetRequestsRequest.MaxPageSize)
            Add(errors, nameof(q.PageSize), $"PageSize must be between 1 and {GetRequestsRequest.MaxPageSize}.");

        if (q.SearchTerm?.Length > GetRequestsRequest.MaxSearchLength)
            Add(errors, nameof(q.SearchTerm), $"SearchTerm cannot exceed {GetRequestsRequest.MaxSearchLength} characters.");

        if (q.Status.HasValue && !Enum.IsDefined(typeof(RequestStatus), q.Status.Value))
            Add(errors, nameof(q.Status), $"Unknown status '{q.Status}'.");

        if (q.Priority.HasValue && !Enum.IsDefined(typeof(RequestPriority), q.Priority.Value))
            Add(errors, nameof(q.Priority), $"Unknown priority '{q.Priority}'.");

        if (!GetRequestsRequest.SortableFields.Contains(q.SortBy, StringComparer.OrdinalIgnoreCase))
            Add(errors, nameof(q.SortBy), $"SortBy must be one of: {string.Join(", ", GetRequestsRequest.SortableFields)}.");

        if (q.CreatedFrom.HasValue && q.CreatedTo.HasValue && q.CreatedFrom.Value.Date > q.CreatedTo.Value.Date)
            Add(errors, nameof(q.CreatedFrom), "CreatedFrom must be earlier than or equal to CreatedTo.");

        return ToResult(errors);
    }

    public static Dictionary<string, string[]>? Validate(BulkUpdateStatusRequest r)
    {
        var errors = new Dictionary<string, List<string>>();

        if (!Enum.IsDefined(typeof(RequestStatus), r.Status))
            Add(errors, nameof(r.Status), $"Unknown status '{r.Status}'.");

        if (r.Items is null || r.Items.Count == 0)
        {
            Add(errors, nameof(r.Items), "At least one item is required.");
        }
        else
        {
            if (r.Items.Count > BulkUpdateStatusRequest.MaxItems)
                Add(errors, nameof(r.Items), $"A bulk update is limited to {BulkUpdateStatusRequest.MaxItems} items.");

            if (r.Items.Any(i => i.Id <= 0))
                Add(errors, nameof(r.Items), "Every item must have a positive id.");

            var duplicates = r.Items.GroupBy(i => i.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicates.Count > 0)
                Add(errors, nameof(r.Items), $"Duplicate ids: {string.Join(", ", duplicates)}.");
        }

        return ToResult(errors);
    }

    private static void Add(Dictionary<string, List<string>> errors, string field, string message)
    {
        if (!errors.TryGetValue(field, out var list))
            errors[field] = list = new List<string>();
        list.Add(message);
    }

    private static Dictionary<string, string[]>? ToResult(Dictionary<string, List<string>> errors) =>
        errors.Count == 0 ? null : errors.ToDictionary(e => e.Key, e => e.Value.ToArray());
}
