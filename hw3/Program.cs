using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var startedAt = (DateTimeOffset?)null;

app.Lifetime.ApplicationStarted.Register(() =>
{
    startedAt = DateTimeOffset.UtcNow;
    app.Logger.LogInformation("HOST LIFECYCLE | ApplicationStarted | {StartedAt}", startedAt);
});

app.Lifetime.ApplicationStopping.Register(() =>
    app.Logger.LogInformation("HOST LIFECYCLE | ApplicationStopping"));

app.Lifetime.ApplicationStopped.Register(() =>
    app.Logger.LogInformation("HOST LIFECYCLE | ApplicationStopped"));

app.Logger.LogInformation("HOST LIFECYCLE | Configuring middleware and endpoints");

app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    var requestId = context.TraceIdentifier;
    context.Response.Headers["X-Request-Id"] = requestId;

    app.Logger.LogInformation(
        "MIDDLEWARE BEFORE | {RequestId} | {Method} {Path}",
        requestId,
        context.Request.Method,
        context.Request.Path);

    try
    {
        await next(context);
    }
    finally
    {
        stopwatch.Stop();
        app.Logger.LogInformation(
            "MIDDLEWARE AFTER | {RequestId} | HTTP {StatusCode} | {ElapsedMilliseconds} ms",
            requestId,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);
    }
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/lifecycle", () => Results.Ok(new
{
    status = "ApplicationStarted",
    startedAt
}));

app.MapPost("/api/applications", (ApplicationRequest submission, HttpContext context) =>
{
    var errors = new Dictionary<string, string[]>();

    if (string.IsNullOrWhiteSpace(submission.Name))
    {
        errors["name"] = new[] { "Укажите имя." };
    }

    if (submission.Age is < 14 or > 120)
    {
        errors["age"] = new[] { "Возраст должен быть от 14 до 120 лет." };
    }

    if (string.IsNullOrWhiteSpace(submission.City))
    {
        errors["city"] = new[] { "Укажите город." };
    }

    if (!new EmailAddressAttribute().IsValid(submission.Email))
    {
        errors["email"] = new[] { "Укажите корректный адрес электронной почты." };
    }

    if (string.IsNullOrWhiteSpace(submission.Purpose))
    {
        errors["purpose"] = new[] { "Выберите цель обращения." };
    }

    if (errors.Count > 0)
    {
        app.Logger.LogWarning(
            "ENDPOINT REJECTED | {RequestId} | Invalid application data",
            context.TraceIdentifier);
        return Results.ValidationProblem(errors);
    }

    var profile = submission with
    {
        Name = submission.Name.Trim(),
        City = submission.City.Trim(),
        Email = submission.Email.Trim(),
        Purpose = submission.Purpose.Trim(),
        Phone = submission.Phone?.Trim(),
        About = submission.About?.Trim()
    };

    app.Logger.LogInformation(
        "ENDPOINT COMPLETED | {RequestId} | Application accepted",
        context.TraceIdentifier);

    return Results.Ok(new
    {
        message = "Заявка успешно обработана.",
        requestId = context.TraceIdentifier,
        submittedAt = DateTimeOffset.UtcNow,
        profile
    });
});

app.Run();

public sealed record ApplicationRequest(
    string Name,
    int Age,
    string City,
    string Email,
    string Purpose,
    string? Phone,
    string? About);
