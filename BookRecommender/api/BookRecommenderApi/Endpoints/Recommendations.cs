using BookRecommenderApi.Models;
using BookRecommenderApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;

namespace BookRecommenderApi.Endpoints;

public static class Recommendations
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/recommendations").RequireAuthorization();
        group.MapPost("/", Create);
    }

    static async Task<Results<Ok<RecommendationsResult>, BadRequest<ApiError>, UnauthorizedHttpResult>> Create(
        BookRecommendationRequest req,
        ClaimsPrincipal principal,
        IUserService users,
        IBookRecommendationService recs,
        IBookService books,
        IConfiguration config)
    {
        var idRaw = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(idRaw, out var userId))
            return TypedResults.Unauthorized();

        if (!(await users.GetReadingHistory(userId)).Any())
            return TypedResults.BadRequest(new ApiError("No reading history found. Please add some books to your library first."));

        var apiKey = config["OpenAI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return TypedResults.BadRequest(new ApiError("OpenAI API key is not configured."));

        var ai = await recs.GetAiRecommendationsAsync(userId, apiKey, req.MaxRecommendations, req.AdditionalPreferences);
        if (ai is null || ai.Count == 0)
            return TypedResults.BadRequest(new ApiError("AI returned no recommendations."));

        var recommendations = ai.Select(BookRecommendationResponse.FromAiRecommendation).ToList();

        foreach (var r in recommendations)
        {
            var existing = await books.GetBookByTitleAndAuthor(r.Title, r.Author);
            if (existing is not null)
            {
                r.IsInDatabase = true;
                r.DatabaseBookId = existing.Id;
            }
        }

        var result = new RecommendationsResult
        {
            Recommendations = recommendations.Take(req.MaxRecommendations).ToList(),
            RequestId = Guid.NewGuid().ToString(),
            Success = true
        };

        return TypedResults.Ok(result);
    }
}
