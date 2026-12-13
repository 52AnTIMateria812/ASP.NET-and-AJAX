using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureFilesMvc.Web.Models.Files;
using SecureFilesMvc.Web.Security;
using SecureFilesMvc.Web.Services;

namespace SecureFilesMvc.Web.Controllers.Api;

[ApiController]
[Route("api/files")]
[Authorize(AuthenticationSchemes = ApiKeyAuthenticationHandler.SchemeName)]
public sealed class FilesApiController(
    IFileStorageService storage,
    IFileValidationService validator,
    ILogger<FilesApiController> logger) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.ReadFiles)]
    [ProducesResponseType(typeof(IReadOnlyList<FileMetaDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<FileMetaDto>> List() => Ok(storage.GetAll());

    [HttpPost]
    [Authorize(Policy = Policies.WriteFiles)]
    [RequestSizeLimit(FileValidationService.MaxRequestBodyBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = FileValidationService.MaxRequestBodyBytes)]
    [ProducesResponseType(typeof(FileMetaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(
        [FromForm] IFormFile? file,
        [FromForm] string? description,
        CancellationToken cancellationToken)
    {
        if (file is null)
            return ApiFailure("no_file", "В запросе отсутствует файл.", StatusCodes.Status400BadRequest);

        if (description?.Length > 500)
            return ApiFailure("invalid_description", "Описание не должно превышать 500 символов.",
                StatusCodes.Status400BadRequest);

        var validation = await validator.ValidateAsync(file, cancellationToken);
        if (!validation.IsValid)
        {
            logger.LogWarning("API upload rejected: {Reason}", validation.Error);
            return ApiFailure("validation_failed", validation.Error!, StatusCodes.Status400BadRequest);
        }

        await using var content = file.OpenReadStream();
        var metadata = await storage.SaveAsync(
            content,
            file.FileName,
            validation.ContentType!,
            description,
            file.Length,
            cancellationToken);

        return CreatedAtAction(nameof(Download), new { id = metadata.Id }, metadata);
    }

    [HttpGet("{id}")]
    [Authorize(Policy = Policies.ReadFiles)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(string id, CancellationToken cancellationToken)
    {
        var download = await storage.OpenReadAsync(id, cancellationToken);
        if (download is null)
            return ApiFailure("not_found", "Файл не найден.", StatusCodes.Status404NotFound);

        return File(
            download.Content,
            download.Metadata.ContentType,
            download.Metadata.Name,
            enableRangeProcessing: true);
    }

    private ObjectResult ApiFailure(string code, string message, int statusCode) =>
        StatusCode(statusCode, new ApiError(
            code,
            message,
            HttpContext.Items["RequestId"]?.ToString() ?? HttpContext.TraceIdentifier));
}
