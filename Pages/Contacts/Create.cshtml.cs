using ContactsApp.Models;
using ContactsApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContactsApp.Pages.Contacts;

public class CreateModel : PageModel
{
    private readonly IContactService _contactService;

    public CreateModel(IContactService contactService)
    {
        _contactService = contactService;
    }

    [BindProperty]
    public Contact Contact { get; set; } = new();

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        _contactService.Add(Contact);
        return RedirectToPage("/Index");
    }
}
