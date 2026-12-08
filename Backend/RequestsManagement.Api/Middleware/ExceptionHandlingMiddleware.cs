namespace RequestsManagement.Api.Middleware;

/// <summary>
/// Global error handling. Returns RFC 7807 ProblemDetails for:
/// - malformed requests (invalid JSON body, wrong types) -> 400
/// - client disconnected / request cancelled -> no error logged
/// - any unexpected exception -> 500, details logged but never returned to the client
/// Business errors (400/404/409) are returned by the endpoints themselves.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BadHttpRequestException ex)
        {
            _logger.LogWarning("Bad request on {Method} {Path}: {Reason}", context.Request.Method, context.Request.Path, ex.Message);
            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, "Invalid request", "The request body or parameters are malformed.");
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away (e.g. Angular cancelled a superseded search) - not a server error.
            _logger.LogDebug("Request {Method} {Path} was cancelled by the client", context.Request.Method, context.Request.Path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred.");
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, int statusCode, string title, string detail)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        await Results.Problem(statusCode: statusCode, title: title, detail: detail).ExecuteAsync(context);
    }
}
