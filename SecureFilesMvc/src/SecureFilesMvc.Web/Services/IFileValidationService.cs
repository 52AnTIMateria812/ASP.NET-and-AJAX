using Microsoft.AspNetCore.Http;

namespace SecureFilesMvc.Web.Services;

public sealed record FileValidationResult(bool IsValid, string? Error, string? ContentType)
{
    public static FileValidationResult Valid(string contentType) => new(true, null, contentType);

    public static FileValidationResult Invalid(string error) => new(false, error, null);
}

public interface IFileValidationService
{
    Task<FileValidationResult> ValidateAsync(IFormFile file, CancellationToken cancellationToken);
}
