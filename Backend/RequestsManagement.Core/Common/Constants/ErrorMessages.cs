namespace RequestsManagement.Core.Common.Constants;

/// <summary>
/// Centralized error messages for consistency
/// </summary>
public static class ErrorMessages
{
    public const string RequestNotFound = "Request with ID {0} not found";
    public const string InvalidStatus = "Invalid status value: {0}";
    public const string InvalidRowVersion = "Invalid RowVersion format";
    public const string ConcurrencyConflict = "The request has been modified by another user";
    public const string InvalidTransition = "Status change from {0} to {1} is not allowed. Allowed: {2}";
    public const string StatusUpdated = "Status updated successfully";
}
