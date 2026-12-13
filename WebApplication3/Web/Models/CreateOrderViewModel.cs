using System.ComponentModel.DataAnnotations;

namespace WebApplication3.Web.Models
{

    public class CreateOrderViewModel
    {
        [Required(ErrorMessage = "Укажите email")]
        [EmailAddress(ErrorMessage = "Некорректный email")]
        [Display(Name = "Email клиента")]
        public string CustomerEmail { get; set; } = "";

        [MinLength(1, ErrorMessage = "Добавьте хотя бы один товар")]
        public List<CreateOrderItemViewModel> Items { get; set; } = [new()];

        public List<ProductOptionViewModel> Products { get; set; } = new();
    }

    public class CreateOrderItemViewModel
    {
        [Required(ErrorMessage = "Укажите ProductId")]
        public Guid ProductId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Количество должно быть больше нуля")]
        public int Quantity { get; set; } = 1;
    }

    public sealed record ProductOptionViewModel(
        Guid Id,
        string Name,
        decimal Price,
        int Stock);
}
