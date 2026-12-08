using ContactsApp.Models;
using ContactsApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContactsApp.Pages.Contacts;

public class EditModel : PageModel
{
    private readonly IContactService _contactService;

    public EditModel(IContactService contactService)
    {
        _contactService = contactService;
    }

    [BindProperty]
    public Contact Contact { get; set; } = new();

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
        if (id != Contact.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!_contactService.Update(Contact))
        {
            return NotFound();
        }

        return RedirectToPage("/Index");
    }
}
