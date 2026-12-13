using SecureFilesMvc.Web.Models.Files;

namespace SecureFilesMvc.Web.Services;

public sealed record FileDownload(Stream Content, FileMetaDto Metadata);

public interface IFileStorageService
{
    IReadOnlyList<FileMetaDto> GetAll();

    Task<FileMetaDto> SaveAsync(
        Stream content,
        string originalName,
        string contentType,
        string? description,
        long expectedLength,
        CancellationToken cancellationToken);

    Task<FileDownload?> OpenReadAsync(string id, CancellationToken cancellationToken);
}
