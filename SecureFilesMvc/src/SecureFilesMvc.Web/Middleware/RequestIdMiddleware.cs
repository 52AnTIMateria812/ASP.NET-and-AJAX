namespace SecureFilesMvc.Web.Middleware;

public sealed class RequestIdMiddleware(
    RequestDelegate next,
    ILogger<RequestIdMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.Request.Headers["X-Request-Id"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(requestId)
            || requestId.Length > 64
            || requestId.Any(character =>
                !char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_' and not '.'))
        {
            requestId = Guid.NewGuid().ToString("N");
        }

        context.Items["RequestId"] = requestId;
        context.Response.Headers["X-Request-Id"] = requestId;
        using (logger.BeginScope(new Dictionary<string, object> { ["RequestId"] = requestId }))
            await next(context);
    }
}
