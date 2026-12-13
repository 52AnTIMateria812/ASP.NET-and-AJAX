using Asp.Versioning;
using BookStore.Api.Models;
using BookStore.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.FeatureManagement;

namespace BookStore.Api.Controllers.V2;

[ApiController]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/books")]
[Route("api/books")]
[Produces("application/json")]
public sealed class BooksController(
    IBookRepository repository,
    IFeatureManager features) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BookV2Response>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookV2Response>>> GetAll()
    {
        if (!await features.IsEnabledAsync("BooksV2"))
            return FeatureUnavailable();

        return Ok(repository.GetAll().Select(ToResponse).ToArray());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BookV2Response), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookV2Response>> GetById(int id)
    {
        if (!await features.IsEnabledAsync("BooksV2"))
            return FeatureUnavailable();

        var book = repository.GetById(id);
        return book is null ? NotFound() : Ok(ToResponse(book));
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookV2Response), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BookV2Response>> Create(CreateBookV2Request request)
    {
        if (!await features.IsEnabledAsync("BooksV2"))
            return FeatureUnavailable();

        var book = repository.Add(new Book
        {
            Title = request.Title.Trim(),
            Author = request.Author.Trim(),
            Price = request.Price.Amount,
            Currency = request.Price.Currency,
            Isbn = string.IsNullOrWhiteSpace(request.Isbn) ? null : request.Isbn.Trim()
        });

        return CreatedAtAction(
            nameof(GetById),
            new { version = "2.0", id = book.Id },
            ToResponse(book));
    }

    private NotFoundObjectResult FeatureUnavailable() => NotFound(new ProblemDetails
    {
        Title = "API version unavailable",
        Detail = "The v2 API is disabled by the BooksV2 feature flag.",
        Status = StatusCodes.Status404NotFound
    });

    private static BookV2Response ToResponse(Book book) => new()
    {
        Id = book.Id,
        Title = book.Title,
        Author = book.Author,
        Isbn = book.Isbn,
        Price = new Money { Amount = book.Price, Currency = book.Currency }
    };
}
