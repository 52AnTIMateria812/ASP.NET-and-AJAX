namespace SecureFilesMvc.Web.Models.Files;

public sealed record ApiError(string Code, string Message, string? CorrelationId);
