using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HW5.Web.Models;

public sealed class CreateOrderViewModel
{
    [Required, EmailAddress, StringLength(254)]
    [Display(Name = "Электронная почта")]
    public string CustomerEmail { get; set; } = "";

    [Required(ErrorMessage = "Выберите товар.")]
    [Display(Name = "Товар")]
    public Guid? ProductId { get; set; }

    [Range(1, 1000, ErrorMessage = "Количество должно быть от 1 до 1000.")]
    [Display(Name = "Количество")]
    public int Quantity { get; set; } = 1;

    public IReadOnlyList<SelectListItem> Products { get; set; } = [];
}
