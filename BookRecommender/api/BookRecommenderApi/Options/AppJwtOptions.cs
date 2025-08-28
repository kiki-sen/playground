namespace BookRecommenderApi.Options
{
    public sealed class AppJwtOptions
    {
        public string SecretKey { get; init; } = "MyVeryLongSecretKeyForJWT_MustBeAtLeast32Characters!!";
        public string Issuer { get; init; } = "BookRecommenderApi";
        public string Audience { get; init; } = "BookRecommenderApp";
    }
}
