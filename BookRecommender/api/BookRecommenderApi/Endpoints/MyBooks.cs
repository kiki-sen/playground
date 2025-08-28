// Endpoints/MyBooks.cs
using System.Security.Claims;
using BookRecommenderApi.Models;
using BookRecommenderApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookRecommenderApi.Endpoints;

public static class MyBooks
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/my-books").RequireAuthorization();

        g.MapPost("/", AddOrUpdate);
        g.MapGet("/", GetMine);
        g.MapPut("/{id:int}", UpdateStatus);
        g.MapDelete("/{id:int}", Remove);
    }

    // POST /api/my-books
    // Returns either 201 Created<MessageResponse> or 200 Ok<MessageResponse>, or 401
    static async Task<Results<Created<MessageResponse>, Ok<MessageResponse>, UnauthorizedHttpResult>> AddOrUpdate(
        AddBookToUserRequest req,
        ClaimsPrincipal principal,
        IUserService users)
    {
        var idRaw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idRaw, out var userId))
            return TypedResults.Unauthorized();

        var existed = await users.UserBookExists(userId, req.BookId);
        var userBook = await users.AddBookToUserCollection(userId, req.BookId, req.ReadingStatus);

        if (existed)
            return TypedResults.Ok(new MessageResponse("Book status updated in your library"));

        // NOTE: first arg is URI (positional), not named 'location'
        return TypedResults.Created(
            $"/api/my-books/{userBook.Id}",
            new MessageResponse("Book added to your library")
        );
    }


    // GET /api/my-books
    static async Task<Results<Ok<IEnumerable<UserBookResponse>>, UnauthorizedHttpResult>> GetMine(
        ClaimsPrincipal principal,
        IUserService users)
    {
        var idRaw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idRaw, out var userId))
            return TypedResults.Unauthorized();

        var mine = await users.GetUserBooks(userId);
        var dto = mine.Select(UserBookResponse.FromUserBook);
        return TypedResults.Ok(dto);
    }

    // PUT /api/my-books/{id}
    static async Task<Results<Ok<UserBookResponse>, NotFound<ApiError>, UnauthorizedHttpResult>> UpdateStatus(
        int id,
        UpdateUserBookRequest req,
        ClaimsPrincipal principal,
        IUserService users)
    {
        var idRaw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idRaw, out var userId))
            return TypedResults.Unauthorized();

        var userBook = await users.GetUserBookById(userId, id);
        if (userBook is null)
            return TypedResults.NotFound(new ApiError("Book not found in your library"));

        users.UpdateUserBook(userBook.Id, req.ReadingStatus, req.Rating, req.Review, req.DateStarted, req.DateFinished);

        return TypedResults.Ok(UserBookResponse.FromUserBook(userBook));
    }

    // DELETE /api/my-books/{id}
    static async Task<Results<Ok<MessageResponse>, NotFound<ApiError>, UnauthorizedHttpResult>> Remove(
        int id,
        ClaimsPrincipal principal,
        IUserService users)
    {
        var idRaw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idRaw, out var userId))
            return TypedResults.Unauthorized();

        var removed = await users.RemoveUserBookById(id, userId);
        if (!removed)
            return TypedResults.NotFound(new ApiError("Book not found in your library"));

        return TypedResults.Ok(new MessageResponse("Book removed from your library"));
    }
}
