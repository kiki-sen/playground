// Endpoints/Books.cs
using System.Security.Claims;
using BookRecommenderApi.Models;
using BookRecommenderApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookRecommenderApi.Endpoints;

public static class Books
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/books");

        g.MapGet("/", GetAll);
        g.MapGet("/{id:int}", GetById).WithName("GetBookById"); // name the route
        g.MapPost("/", Create).RequireAuthorization();
    }

    static async Task<Ok<IEnumerable<BookResponse>>> GetAll(IBookService books)
    {
        var entities = await books.GetBooks();
        var result = entities.Select(BookResponse.FromBook);
        return TypedResults.Ok(result);
    }

    static async Task<Results<Ok<BookResponse>, NotFound<ApiError>>> GetById(
        int id,
        IBookService books)
    {
        var entity = await books.GetBookById(id);
        if (entity is null)
            return TypedResults.NotFound(new ApiError("Book not found."));

        return TypedResults.Ok(BookResponse.FromBook(entity));
    }

    static async Task<Results<CreatedAtRoute<BookResponse>, UnauthorizedHttpResult>> Create(
        CreateBookRequest req,
        ClaimsPrincipal principal,
        IBookService books)
    {
        var idRaw = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idRaw, out var userId)) return TypedResults.Unauthorized();

        var created = await books.AddBook( // <-- async create
            req.Title, req.Author, req.ISBN, req.Description,
            req.PublicationDate, req.Genre, req.PageCount, req.CoverImageUrl, userId);

        var reloaded = await books.GetBookById(created.Id); // returns Book? / null
        var dto = BookResponse.FromBook(reloaded ?? created); // now both sides are Book

        return TypedResults.CreatedAtRoute(
            value: dto,
            routeName: "GetBookById",
            routeValues: new { id = created.Id }
        );
    }
}

