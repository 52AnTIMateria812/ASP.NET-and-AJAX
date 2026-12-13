using BookStore.Api.Models;

namespace BookStore.Api.Services;

public sealed class InMemoryBookRepository : IBookRepository
{
    private readonly object _lock = new();
    private readonly List<Book> _books =
    [
        new Book
        {
            Id = 1,
            Title = "CLR via C#",
            Author = "Jeffrey Richter",
            Price = 3500m,
            Isbn = "978-0735667457"
        },
        new Book
        {
            Id = 2,
            Title = "ASP.NET Core in Action",
            Author = "Andrew Lock",
            Price = 4200m,
            Isbn = "978-1633438620"
        },
        new Book
        {
            Id = 3,
            Title = "Domain-Driven Design",
            Author = "Eric Evans",
            Price = 5100m,
            Isbn = "978-0321125217"
        }
    ];
    private int _nextId = 4;

    public IReadOnlyList<Book> GetAll()
    {
        lock (_lock)
            return _books.Select(Clone).ToArray();
    }

    public Book? GetById(int id)
    {
        lock (_lock)
        {
            var book = _books.FirstOrDefault(book => book.Id == id);
            return book is null ? null : Clone(book);
        }
    }

    public Book Add(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);

        lock (_lock)
        {
            var storedBook = Clone(book);
            storedBook.Id = _nextId++;
            _books.Add(storedBook);
            return Clone(storedBook);
        }
    }

    public bool Delete(int id)
    {
        lock (_lock)
        {
            var book = _books.FirstOrDefault(book => book.Id == id);
            return book is not null && _books.Remove(book);
        }
    }

    private static Book Clone(Book book) => new()
    {
        Id = book.Id,
        Title = book.Title,
        Author = book.Author,
        Price = book.Price,
        Currency = book.Currency,
        Isbn = book.Isbn
    };
}
