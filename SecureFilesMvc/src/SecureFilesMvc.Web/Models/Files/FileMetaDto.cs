namespace SecureFilesMvc.Web.Models.Files;

public sealed record FileMetaDto(
    string Id,
    string Name,
    long Size,
    string ContentType,
    DateTimeOffset UploadedAt,
    string? Description);
