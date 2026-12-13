using Microsoft.AspNetCore.Mvc;
using SecureFilesMvc.Web.Models.Files;
using SecureFilesMvc.Web.Services;

namespace SecureFilesMvc.Web.Controllers;

public sealed class FilesController(
    IFileStorageService storage,
    IFileValidationService validator,
    ILogger<FilesController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(CreatePageModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(FileValidationService.MaxRequestBodyBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = FileValidationService.MaxRequestBodyBytes)]
    public async Task<IActionResult> Upload(FilePageViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || model.Upload.File is null)
            return View("Index", RefreshFiles(model));

        var file = model.Upload.File;
        var validation = await validator.ValidateAsync(file, cancellationToken);
        if (!validation.IsValid)
        {
            ModelState.AddModelError("Upload.File", validation.Error!);
            return View("Index", RefreshFiles(model));
        }

        await using var content = file.OpenReadStream();
        var metadata = await storage.SaveAsync(
            content,
            file.FileName,
            validation.ContentType!,
            model.Upload.Description,
            file.Length,
            cancellationToken);

        logger.LogInformation("File {FileId} uploaded from MVC form", metadata.Id);
        TempData["StatusMessage"] = $"Файл «{metadata.Name}» загружен.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Download(string id, CancellationToken cancellationToken)
    {
        var download = await storage.OpenReadAsync(id, cancellationToken);
        if (download is null)
            return NotFound();

        return File(
            download.Content,
            download.Metadata.ContentType,
            download.Metadata.Name,
            enableRangeProcessing: true);
    }

    private FilePageViewModel CreatePageModel() => new()
    {
        Files = storage.GetAll()
    };

    private FilePageViewModel RefreshFiles(FilePageViewModel model)
    {
        model.Files = storage.GetAll();
        return model;
    }
}
