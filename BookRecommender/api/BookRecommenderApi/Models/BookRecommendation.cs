namespace BookRecommenderApi.Models;

public class BookRecommendationRequest
{
    public int MaxRecommendations { get; set; } = 5;
    public string? AdditionalPreferences { get; set; }
}

public class UserBookForRecommendation
{
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Genre { get; set; }
    public ReadingStatus ReadingStatus { get; set; }
    public int? Rating { get; set; }
    public string? Review { get; set; }

    public static UserBookForRecommendation FromUserBook(UserBook ub)
    {
        return new UserBookForRecommendation
        {
            Title = ub.Book.Title,
            Author = ub.Book.Author,
            Genre = ub.Book.Genre,
            ReadingStatus = ub.ReadingStatus,
            Rating = ub.Rating,
            Review = ub.Review
        };
    }
}

public class BookRecommendationResponse
{
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Genre { get; set; }
    public string? Description { get; set; }
    public string? ISBN { get; set; }
    public string? PublicationYear { get; set; }
    public string RecommendationReason { get; set; } = string.Empty;
    public bool IsInDatabase { get; set; } = false;
    public int? DatabaseBookId { get; set; }
    public static BookRecommendationResponse FromAiRecommendation(AiRecommendation r)
    {
        return new BookRecommendationResponse
        {
            Title = r.Title,
            Author = r.Author,
            Genre = r.Genre,
            PublicationYear = r.Year,
            Description = r.Description,
            IsInDatabase = false
        };
    }
}

public class RecommendationsResult
{
    public List<BookRecommendationResponse> Recommendations { get; set; } = new List<BookRecommendationResponse>();
    public string RequestId { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string? ErrorMessage { get; set; }
    public bool Success { get; set; } = true;
}
