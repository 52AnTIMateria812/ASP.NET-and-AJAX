namespace SecureFilesMvc.Web.Models.Files;

public sealed class FilePageViewModel
{
    public FileUploadRequest Upload { get; set; } = new();

    public IReadOnlyList<FileMetaDto> Files { get; set; } = Array.Empty<FileMetaDto>();
}
