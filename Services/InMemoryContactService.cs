using ContactsApp.Models;

namespace ContactsApp.Services;

public class InMemoryContactService : IContactService
{
    private readonly object _gate = new();
    private readonly Dictionary<int, Contact> _contacts = new();
    private int _nextId = 1;

    public IReadOnlyList<Contact> GetAll(string? search = null)
    {
        lock (_gate)
        {
            IEnumerable<Contact> contacts = _contacts.Values;

            if (!string.IsNullOrWhiteSpace(search))
            {
                contacts = contacts.Where(contact =>
                    contact.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (contact.Company?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return contacts
                .OrderBy(contact => contact.FullName, StringComparer.CurrentCultureIgnoreCase)
                .Select(Clone)
                .ToList();
        }
    }

    public Contact? GetById(int id)
    {
        lock (_gate)
        {
            return _contacts.TryGetValue(id, out var contact) ? Clone(contact) : null;
        }
    }

    public Contact Add(Contact contact)
    {
        lock (_gate)
        {
            var storedContact = Clone(contact);
            storedContact.Id = _nextId++;
            _contacts.Add(storedContact.Id, storedContact);
            return Clone(storedContact);
        }
    }

    public bool Update(Contact contact)
    {
        lock (_gate)
        {
            if (!_contacts.ContainsKey(contact.Id))
            {
                return false;
            }

            _contacts[contact.Id] = Clone(contact);
            return true;
        }
    }

    public bool Delete(int id)
    {
        lock (_gate)
        {
            return _contacts.Remove(id);
        }
    }

    private static Contact Clone(Contact contact) => new()
    {
        Id = contact.Id,
        FullName = contact.FullName,
        Email = contact.Email,
        Phone = contact.Phone,
        Company = contact.Company
    };
}
