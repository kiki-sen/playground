// Endpoints/Auth.cs
using System.Security.Claims;
using BookRecommenderApi.Models;
using BookRecommenderApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookRecommenderApi.Endpoints;

public static class Auth
{
    public static void Map(WebApplication app)
    {
        var g = app.MapGroup("/api/auth");

        g.MapPost("/register", Register);
        g.MapPost("/login", Login);
        g.MapGet("/me", Me).RequireAuthorization();
    }

    static async Task<Results<Ok<AuthResponse>, BadRequest<ApiError>>> Register(
        RegisterRequest request,
        IUserService users,
        IJwtService jwt)
    {
        if (request.Password != request.ConfirmPassword)
            return TypedResults.BadRequest(new ApiError("Passwords do not match."));

        if (await users.UserExists(request.Email))
            return TypedResults.BadRequest(new ApiError("Email already registered."));

        var user = await users.CreateUser(request.Email, BCrypt.Net.BCrypt.HashPassword(request.Password));
        var token = jwt.GenerateToken(user);
        var expires = DateTime.UtcNow.AddHours(24);

        return TypedResults.Ok(new AuthResponse(user.Id, user.Email, token, expires));
    }

    static async Task<Results<Ok<AuthResponse>, BadRequest<ApiError>>> Login(
        LoginRequest request,
        IUserService users,
        IJwtService jwt)
    {
        var user = await users.GetUserByEmail(request.Email);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return TypedResults.BadRequest(new ApiError("Invalid email or password."));

        var token = jwt.GenerateToken(user);
        var expires = DateTime.UtcNow.AddHours(24);

        return TypedResults.Ok(new AuthResponse(user.Id, user.Email, token, expires));
    }

    static async Task<Results<Ok<UserInfo>, UnauthorizedHttpResult, NotFound<ApiError>>> Me(
        ClaimsPrincipal principal,
        IUserService users)
    {
        var idRaw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idRaw, out var userId))
            return TypedResults.Unauthorized();

        var user = await users.GetUserById(userId);
        if (user is null)
            return TypedResults.NotFound(new ApiError("User not found."));

        return TypedResults.Ok(new UserInfo(user.Id, user.Email, user.CreatedAt));
    }
}
