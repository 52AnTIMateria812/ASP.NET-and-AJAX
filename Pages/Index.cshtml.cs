using ContactsApp.Models;
using ContactsApp.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContactsApp.Pages;

public class IndexModel : PageModel
{
    private readonly IContactService _contactService;

    public IndexModel(IContactService contactService)
    {
        _contactService = contactService;
    }

    public IReadOnlyList<Contact> Contacts { get; private set; } = Array.Empty<Contact>();
    public string? Search { get; private set; }

    public void OnGet(string? search)
    {
        Search = search;
        Contacts = _contactService.GetAll(search);
    }
}
