using System.Web;

namespace RequestsManagement.Api.Endpoints;

/// <summary>
/// Resolves the name written to the audit (ChangedBy).
/// The system has no authentication yet, so the client sends the user name in the X-User-Name header.
/// With authentication this becomes the authenticated user's claim (see README - known limitation).
/// </summary>
public static class CurrentUser
{
    public const string HeaderName = "X-User-Name";
    public const string Anonymous = "anonymous";
    private const int MaxLength = 100;

    public static string GetName(HttpContext context)
    {
        string? rawName = context.Request.Headers[HeaderName].ToString().Trim();
        if (string.IsNullOrEmpty(rawName))
            return Anonymous;
        
        // Decode URL-encoded name (supports Hebrew and other non-ASCII characters)
        string name = HttpUtility.UrlDecode(rawName);
        return string.IsNullOrEmpty(name) || name.Length > MaxLength ? Anonymous : name;
    }
}
