namespace RequestsManagement.Core.Common.DTO;

/// <summary>
/// Error codes for service responses.
/// </summary>
public enum ErrorCode
{
    None = 0,
    NotFound = 1,
    ValidationError = 2,
    ConcurrencyConflict = 3,
    InvalidTransition = 4
}
