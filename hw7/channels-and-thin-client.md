# Channels и тонкий HTTP-клиент в .NET

В этом конспекте рассматриваются две отдельные задачи:

1. передача фоновых работ между HTTP-запросами и обработчиком через `Channel<T>`;
2. изоляция HTTP-вызовов к внешнему API в небольшом типизированном клиенте.

## 1. Очередь фоновых работ на `Channel<T>`

`Channel<T>` — потокобезопасная асинхронная очередь между производителями и потребителями. В ASP.NET Core производителем обычно является endpoint, а потребителем — фоновая служба `BackgroundService`.

Ограниченный канал задаёт максимальную длину очереди. Режим `Wait` не теряет работу при заполнении: запись ждёт, пока потребитель освободит место.

```csharp
using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

var options = new BoundedChannelOptions(capacity: 100)
{
    FullMode = BoundedChannelFullMode.Wait,
    SingleReader = true,
    SingleWriter = false,
    AllowSynchronousContinuations = false
};

var channel = Channel.CreateBounded<Func<CancellationToken, ValueTask>>(options);
```

### Контракт очереди

Веб-слой должен видеть операции постановки и получения работ, но не детали самого канала:

```csharp
public interface IBackgroundTaskQueue
{
    ValueTask QueueAsync(
        Func<CancellationToken, ValueTask> workItem,
        CancellationToken cancellationToken = default);

    ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(
        CancellationToken cancellationToken);
}
```

### Реализация bounded queue

```csharp
public sealed class BackgroundTaskQueue : IBackgroundTaskQueue
{
    private readonly Channel<Func<CancellationToken, ValueTask>> _channel;

    public BackgroundTaskQueue(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        _channel = Channel.CreateBounded<Func<CancellationToken, ValueTask>>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });
    }

    public ValueTask QueueAsync(
        Func<CancellationToken, ValueTask> workItem,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workItem);
        return _channel.Writer.WriteAsync(workItem, cancellationToken);
    }

    public ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(
        CancellationToken cancellationToken) =>
        _channel.Reader.ReadAsync(cancellationToken);
}
```

Операции `WriteAsync` и `ReadAsync` асинхронно ожидают место или сообщение и принимают токен отмены.

### Фоновый потребитель

Исключение отдельной работы нужно обработать внутри цикла: иначе оно может остановить всю фоновую службу.

```csharp
public sealed class QueueConsumerService(
    IBackgroundTaskQueue queue,
    ILogger<QueueConsumerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            Func<CancellationToken, ValueTask> workItem;

            try
            {
                workItem = await queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await workItem(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Фоновая работа завершилась с ошибкой.");
            }
        }
    }
}
```

Токен `stoppingToken` передаётся при остановке приложения. Такая отмена штатна; другие ошибки следует логировать, не скрывая их.

### Регистрация в ASP.NET Core

Очередь должна быть singleton, чтобы HTTP-запросы и Hosted Service работали с одним экземпляром канала.

```csharp
builder.Services.AddSingleton<IBackgroundTaskQueue>(
    new BackgroundTaskQueue(capacity: 100));
builder.Services.AddHostedService<QueueConsumerService>();
```

Endpoint может поставить работу в очередь и сразу вернуть `202 Accepted`:

```csharp
app.MapPost("/api/jobs", async (
    IBackgroundTaskQueue queue,
    CancellationToken cancellationToken) =>
{
    await queue.QueueAsync(
        async ct => await Task.Delay(TimeSpan.FromSeconds(1), ct),
        cancellationToken);

    return Results.Accepted(value: new { status = "queued" });
});
```

Для реального отслеживания состояния задания его ID и статус нужно сохранять отдельно. `Channel<T>` сам по себе хранит только очередь в памяти и не является базой данных. При остановке процесса не обработанные работы теряются; для гарантированной доставки используют устойчивую очередь или хранилище.

Не захватывайте в делегате scoped-сервисы HTTP-запроса: запрос завершится раньше фоновой обработки. Передавайте данные задания, а нужный scope создавайте в обработчике.

## 2. Тонкий типизированный HTTP-клиент

Тонкий клиент знает HTTP-контракт API, но не принимает решения о бизнес-поведении и не отображает UI. Вызывающая сторона выбирает, как показать полученные данные или ошибку.

Практическое разделение:

- **DTO** описывают JSON-запросы и ответы;
- **HttpTransport** собирает и отправляет HTTP-запросы, обрабатывает статусы и JSON;
- **UsersApi** предоставляет предметные методы поверх транспорта;
- **UI или вызывающий код** обрабатывает `ApiResult<T>`.

### Единый тип результата

```csharp
using System.Net;

public enum ApiErrorKind
{
    Network,
    Timeout,
    Http,
    Parse,
    Canceled
}

public sealed record ApiError(
    ApiErrorKind Kind,
    string Message,
    HttpStatusCode? StatusCode = null);

public sealed record ApiResult<T>(
    T? Data,
    HttpStatusCode StatusCode,
    ApiError? Error)
{
    public bool IsSuccess => Error is null;
}
```

Так вызывающая сторона может различить HTTP 404, сетевую ошибку, тайм-аут, ошибку JSON и явную отмену, не перехватывая исключения вокруг каждого вызова.

### Общий транспорт

Транспорт принимает переиспользуемый `HttpClient` и относительный путь. В ASP.NET Core экземпляры клиента обычно создаются через `IHttpClientFactory`.

```csharp
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public sealed class HttpTransport
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _client;
    private readonly Func<string?>? _getToken;

    public HttpTransport(HttpClient client, Func<string?>? getToken = null)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _getToken = getToken;
    }

    public Task<ApiResult<T>> GetAsync<T>(
        string path,
        CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, path, body: null, cancellationToken);

    public Task<ApiResult<T>> PostAsync<T>(
        string path,
        object body,
        CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, path, body, cancellationToken);

    public Task<ApiResult<T>> PutAsync<T>(
        string path,
        object body,
        CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Put, path, body, cancellationToken);

    public Task<ApiResult<T>> PatchAsync<T>(
        string path,
        object body,
        CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Patch, path, body, cancellationToken);

    public Task<ApiResult<T>> DeleteAsync<T>(
        string path,
        CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Delete, path, body: null, cancellationToken);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Accept.ParseAdd("application/json");

        var token = _getToken?.Invoke();
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }

        try
        {
            using var response = await _client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            var statusCode = response.StatusCode;
            var text = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new(default, statusCode,
                    new ApiError(ApiErrorKind.Http, $"Сервер ответил HTTP {(int)statusCode}.", statusCode));
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return new(default, statusCode, null);
            }

            try
            {
                var data = JsonSerializer.Deserialize<T>(text, JsonOptions);
                return new(data, statusCode, null);
            }
            catch (JsonException exception)
            {
                return new(default, statusCode,
                    new ApiError(ApiErrorKind.Parse, exception.Message, statusCode));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new(default, HttpStatusCode.RequestTimeout,
                new ApiError(ApiErrorKind.Canceled, "Запрос отменён вызывающим кодом."));
        }
        catch (TaskCanceledException)
        {
            return new(default, HttpStatusCode.RequestTimeout,
                new ApiError(ApiErrorKind.Timeout, "Истекло время ожидания ответа."));
        }
        catch (HttpRequestException exception)
        {
            return new(default, HttpStatusCode.ServiceUnavailable,
                new ApiError(ApiErrorKind.Network, exception.Message));
        }
    }
}
```

`ResponseHeadersRead` позволяет начать обработку после получения заголовков, не буферизуя весь ответ заранее. Тело ответа читается один раз. Ответы без тела, например `204 No Content`, обрабатываются отдельно. Если API возвращает `ProblemDetails`, транспорт может дополнительно разобрать его в структурированные поля ошибки.

`HttpClient` не следует создавать заново для каждого запроса. Для ASP.NET Core настройте `IHttpClientFactory`:

```csharp
builder.Services.AddHttpClient<HttpTransport>(client =>
{
    client.BaseAddress = new Uri("https://api.example.com/v1/");
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddScoped<UsersApi>();
```

### Предметный клиент и DTO

Предметный API-клиент содержит только соответствие методов маршрутам и типам.

```csharp
public sealed record User(string Id, string Email, string Name);
public sealed record UserListResponse(IReadOnlyList<User> Items, int Total);

public sealed class UsersApi(HttpTransport transport)
{
    public Task<ApiResult<UserListResponse>> ListAsync(
        int page,
        int limit,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync<UserListResponse>(
            $"users?page={page}&limit={limit}",
            cancellationToken);

    public Task<ApiResult<User>> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync<User>(
            $"users/{Uri.EscapeDataString(id)}",
            cancellationToken);
}
```

Значения пути экранируются через `Uri.EscapeDataString`. Для сложных query string используйте построитель параметров URL, а не склейку произвольных строк.

### Практические правила

- Передавайте `CancellationToken` через все уровни запроса.
- Различайте отмену вызывающим кодом и тайм-аут: оба случая могут проявиться как `TaskCanceledException`.
- HTTP-статусы 4xx/5xx проверяйте через `IsSuccessStatusCode`; сами по себе они не означают сетевое исключение.
- Не используйте пустые `catch`: ожидаемые ошибки нужно преобразовать в результат, неожиданные — логировать или передавать выше.
- Не требуйте JSON-объект от успешного ответа без тела.
- Не включайте токены и другие секреты в сообщения ошибок или логи.
