using System.Collections.Concurrent;
using SecureFilesMvc.Web.Models.Files;

namespace SecureFilesMvc.Web.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private sealed record StoredFile(string StoredName, FileMetaDto Metadata);

    private readonly string _root;
    private readonly string _rootPrefix;
    private readonly ILogger<LocalFileStorageService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ConcurrentDictionary<string, StoredFile> _files = new(StringComparer.Ordinal);

    public LocalFileStorageService(
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<LocalFileStorageService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        var relativeDirectory = configuration["SecureFiles:StorageDirectory"] ?? "App_Data/uploads";
        _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, relativeDirectory));
        Directory.CreateDirectory(_root);
        _rootPrefix = Path.EndsInDirectorySeparator(_root) ? _root : _root + Path.DirectorySeparatorChar;
    }

    public IReadOnlyList<FileMetaDto> GetAll() =>
        _files.Values
            .Select(file => file.Metadata)
            .OrderByDescending(file => file.UploadedAt)
            .ToArray();

    public async Task<FileMetaDto> SaveAsync(
        Stream content,
        string originalName,
        string contentType,
        string? description,
        long expectedLength,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        var id = Guid.NewGuid().ToString("N");
        var storedName = id + extension;
        var path = GetContainedPath(storedName);
        var copiedBytes = 0L;
        var complete = false;

        try
        {
            await using (var output = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    copiedBytes += read;
                    if (copiedBytes > FileValidationService.MaxFileSizeBytes)
                        throw new InvalidDataException("File size exceeded the configured limit while saving.");

                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }

            if (copiedBytes != expectedLength)
                throw new InvalidDataException("Uploaded file length changed during storage.");

            var safeName = SanitizeOriginalName(originalName);
            var metadata = new FileMetaDto(
                id,
                safeName,
                copiedBytes,
                contentType,
                DateTimeOffset.UtcNow,
                string.IsNullOrWhiteSpace(description) ? null : description.Trim());
            _files.TryAdd(id, new StoredFile(storedName, metadata));
            complete = true;

            _logger.LogInformation(
                "Stored file {FileId}, size {FileSize}, request {RequestId}",
                id,
                copiedBytes,
                GetRequestId());
            return metadata;
        }
        finally
        {
            if (!complete && File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException exception)
                {
                    _logger.LogError(exception, "Could not remove incomplete upload {FilePath}", path);
                }
            }
        }
    }

    public Task<FileDownload?> OpenReadAsync(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParseExact(id, "N", out _) || !_files.TryGetValue(id, out var storedFile))
            return Task.FromResult<FileDownload?>(null);

        var path = GetContainedPath(storedFile.StoredName);
        if (!File.Exists(path))
        {
            _files.TryRemove(id, out _);
            _logger.LogWarning("Stored file {FileId} is missing from disk", id);
            return Task.FromResult<FileDownload?>(null);
        }

        var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult<FileDownload?>(new FileDownload(stream, storedFile.Metadata));
    }

    private string GetContainedPath(string storedName)
    {
        var path = Path.GetFullPath(Path.Combine(_root, storedName));
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!path.StartsWith(_rootPrefix, comparison))
            throw new InvalidOperationException("The resolved file path is outside the storage directory.");

        return path;
    }

    private static string SanitizeOriginalName(string originalName)
    {
        var leafName = Path.GetFileName(originalName.Replace('\\', '/'));
        var safeName = new string(leafName.Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(safeName))
            return "download";

        return safeName.Length <= 120 ? safeName : safeName[..120];
    }

    private string? GetRequestId() =>
        _httpContextAccessor.HttpContext?.Items["RequestId"]?.ToString();
}
