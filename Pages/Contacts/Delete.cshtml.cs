using ContactsApp.Models;
using ContactsApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContactsApp.Pages.Contacts;

public class DeleteModel : PageModel
{
    private readonly IContactService _contactService;

    public DeleteModel(IContactService contactService)
    {
        _contactService = contactService;
    }

    public Contact Contact { get; private set; } = new();

    public IActionResult OnGet(int id)
    {
        var contact = _contactService.GetById(id);
        if (contact is null)
        {
            return NotFound();
        }

        Contact = contact;
        return Page();
    }

    public IActionResult OnPost(int id)
    {
        if (!_contactService.Delete(id))
        {
            return NotFound();
        }

        return RedirectToPage("/Index");
    }
}
