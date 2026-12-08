using System.ComponentModel.DataAnnotations;

namespace ContactsApp.Models;

public class Contact
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите имя контакта.")]
    [StringLength(200, ErrorMessage = "Имя не должно превышать 200 символов.")]
    [Display(Name = "Имя")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Укажите корректный адрес электронной почты.")]
    [StringLength(254, ErrorMessage = "Email не должен превышать 254 символа.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(50, ErrorMessage = "Телефон не должен превышать 50 символов.")]
    [Display(Name = "Телефон")]
    public string? Phone { get; set; }

    [StringLength(200, ErrorMessage = "Название компании не должно превышать 200 символов.")]
    [Display(Name = "Компания")]
    public string? Company { get; set; }
}
