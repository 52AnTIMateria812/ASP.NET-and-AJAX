using Asp.Versioning;
using BookStore.Api.Models;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.FeatureManagement;

namespace BookStore.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0", Deprecated = true)]
[Route("api/v{version:apiVersion}/books")]
[Route("api/books")]
[Produces("application/json")]
public sealed class BooksController(
    IBookRepository repository,
    IFeatureManager features,
    ILogger<BooksController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BookV1Response>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookV1Response>>> GetAll()
    {
        var includeFullName = await features.IsEnabledAsync("UseFullNameField");
        return Ok(repository.GetAll().Select(book => ToResponse(book, includeFullName)).ToArray());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BookV1Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookV1Response>> GetById(int id)
    {
        var book = repository.GetById(id);
        if (book is null)
        {
            logger.LogInformation("Book {BookId} was not found", id);
            return NotFound(new ProblemDetails
            {
                Title = "Book not found",
                Detail = $"No book exists with id {id}.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var includeFullName = await features.IsEnabledAsync("UseFullNameField");
        return Ok(ToResponse(book, includeFullName));
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookV1Response), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BookV1Response>> Create(CreateBookRequest request)
    {
        var book = repository.Add(new Book
        {
            Title = request.Title.Trim(),
            Author = request.Author.Trim(),
            Price = request.Price,
            Isbn = NormalizeIsbn(request.Isbn)
        });
        var includeFullName = await features.IsEnabledAsync("UseFullNameField");

        return CreatedAtAction(
            nameof(GetById),
            new { version = "1.0", id = book.Id },
            ToResponse(book, includeFullName));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id) => repository.Delete(id) ? NoContent() : NotFound();

    private static BookV1Response ToResponse(Book book, bool includeFullName) => new()
    {
        Id = book.Id,
        Title = book.Title,
        Author = book.Author,
        FullName = includeFullName ? book.Author : null,
        Price = book.Price,
        Isbn = book.Isbn
    };

    private static string? NormalizeIsbn(string? isbn) =>
        string.IsNullOrWhiteSpace(isbn) ? null : isbn.Trim();
}
