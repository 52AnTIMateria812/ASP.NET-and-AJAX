using System.Text;
using Microsoft.AspNetCore.Http;

namespace SecureFilesMvc.Web.Services;

public sealed class FileValidationService : IFileValidationService
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;
    public const long MaxRequestBodyBytes = MaxFileSizeBytes + 64 * 1024;

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly IReadOnlyDictionary<string, string> ContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".txt"] = "text/plain; charset=utf-8"
        };

    public async Task<FileValidationResult> ValidateAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file.Length <= 0)
            return FileValidationResult.Invalid("Файл пуст.");

        if (file.Length > MaxFileSizeBytes)
            return FileValidationResult.Invalid("Максимальный размер файла — 10 МБ.");

        var extension = Path.GetExtension(file.FileName);
        if (!ContentTypes.TryGetValue(extension, out var contentType))
            return FileValidationResult.Invalid("Разрешены только PDF, PNG, JPG и TXT.");

        await using var stream = file.OpenReadStream();
        if (extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
        {
            var textResult = await ValidateTextAsync(stream, cancellationToken);
            return textResult.IsValid ? FileValidationResult.Valid(contentType) : textResult;
        }

        var header = new byte[8];
        var bytesRead = await ReadPrefixAsync(stream, header, cancellationToken);
        var validSignature = extension.ToLowerInvariant() switch
        {
            ".pdf" => bytesRead >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
            ".png" => bytesRead >= 8 && header.AsSpan(0, 8).SequenceEqual(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => bytesRead >= 3 &&
                header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            _ => false
        };

        return validSignature
            ? FileValidationResult.Valid(contentType)
            : FileValidationResult.Invalid("Содержимое файла не соответствует его расширению.");
    }

    private static async Task<FileValidationResult> ValidateTextAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, StrictUtf8, false, 4096, leaveOpen: true);
        var buffer = new char[4096];
        var totalRead = 0;
        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
            {
                totalRead += read;
                for (var index = 0; index < read; index++)
                {
                    var value = buffer[index];
                    if (value == '\0' || (value < 0x20 && value is not '\t' and not '\n' and not '\r'))
                        return FileValidationResult.Invalid("TXT должен содержать обычный текст.");
                }
            }
        }
        catch (DecoderFallbackException)
        {
            return FileValidationResult.Invalid("TXT должен быть в кодировке UTF-8.");
        }

        return totalRead > 0
            ? FileValidationResult.Valid("text/plain; charset=utf-8")
            : FileValidationResult.Invalid("Файл пуст.");
    }

    private static async Task<int> ReadPrefixAsync(
        Stream stream,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        var totalRead = 0;
        while (totalRead < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer[totalRead..], cancellationToken);
            if (read == 0)
                break;

            totalRead += read;
        }

        return totalRead;
    }
}
