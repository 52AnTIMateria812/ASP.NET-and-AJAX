using HW5.Api.Contracts;

namespace HW5.Api.Infrastructure;

public sealed class IdempotencyStore
{
    private readonly Dictionary<string, CachedResponse> responses = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<CachedResponse> GetOrCreateAsync(
        string key,
        Func<Task<CachedResponse>> createResponse)
    {
        await gate.WaitAsync();
        try
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var expiredKey in responses
                         .Where(item => item.Value.ExpiresAt <= now)
                         .Select(item => item.Key)
                         .ToArray())
            {
                responses.Remove(expiredKey);
            }

            if (responses.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var response = await createResponse();
            responses[key] = response;
            return response;
        }
        finally
        {
            gate.Release();
        }
    }

    public sealed record CachedResponse(
        int StatusCode,
        string Location,
        ProductResponse Body,
        DateTimeOffset ExpiresAt);
}
