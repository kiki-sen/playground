namespace BookRecommenderApi.Options
{
    public sealed class CorsOptions
    {
        public const string PolicyName = "AllowAngularApp";
        public string[] AllowedOrigins { get; init; } = ["https://localhost:4200", "http://localhost:4200", "http://localhost:80", "http://localhost"];
    }
}
