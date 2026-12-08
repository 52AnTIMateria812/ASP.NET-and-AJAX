using ContactsApp.Models;

namespace ContactsApp.Services;

public interface IContactService
{
    IReadOnlyList<Contact> GetAll(string? search = null);
    Contact? GetById(int id);
    Contact Add(Contact contact);
    bool Update(Contact contact);
    bool Delete(int id);
}
