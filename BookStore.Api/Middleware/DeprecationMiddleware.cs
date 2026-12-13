using Microsoft.Extensions.Primitives;

namespace BookStore.Api.Middleware;

public sealed class DeprecationMiddleware(
    RequestDelegate next,
    ILogger<DeprecationMiddleware> logger)
{
    private const string SunsetDate = "Thu, 31 Dec 2026 23:59:59 GMT";
    private const string SuccessorLink = "</api/v2/books>; rel=\"successor-version\"";

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsV1Request(context.Request))
        {
            logger.LogWarning(
                "Deprecated v1 endpoint called: {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["Deprecation"] = "true";
                headers["Sunset"] = SunsetDate;
                headers["Link"] = SuccessorLink;
                headers["Warning"] = "299 - \"This API version is deprecated. Use v2.\"";
                return Task.CompletedTask;
            });
        }

        await next(context);
    }

    private static bool IsV1Request(HttpRequest request)
    {
        var path = request.Path.Value ?? string.Empty;
        if (IsVersionedBooksPath(path, "v1"))
            return true;
        if (IsVersionedBooksPath(path, "v2"))
            return false;
        if (!IsUnversionedBooksPath(path))
            return false;

        var requestedVersion = GetRequestedVersion(request);
        return requestedVersion is null || IsVersionOne(requestedVersion);
    }

    private static bool IsVersionedBooksPath(string path, string version)
    {
        var prefix = $"/api/{version}/books";
        return path.Equals(prefix, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsUnversionedBooksPath(string path)
    {
        const string prefix = "/api/books";
        return path.Equals(prefix, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetRequestedVersion(HttpRequest request)
    {
        if (request.Query.TryGetValue("api-version", out StringValues queryVersion) &&
            !StringValues.IsNullOrEmpty(queryVersion))
        {
            return queryVersion.ToString();
        }

        if (request.Headers.TryGetValue("api-version", out StringValues headerVersion) &&
            !StringValues.IsNullOrEmpty(headerVersion))
        {
            return headerVersion.ToString();
        }

        return null;
    }

    private static bool IsVersionOne(string version)
    {
        var value = version.Trim();
        return value.Equals("1", StringComparison.OrdinalIgnoreCase)
            || value.Equals("1.0", StringComparison.OrdinalIgnoreCase);
    }
}
