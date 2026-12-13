using System.ComponentModel.DataAnnotations;

namespace SecureFilesMvc.Web.Models.Files;

public sealed class FileUploadRequest
{
    [Required(ErrorMessage = "Выберите файл.")]
    public IFormFile? File { get; set; }

    [StringLength(500, ErrorMessage = "Описание не должно превышать 500 символов.")]
    public string? Description { get; set; }
}
