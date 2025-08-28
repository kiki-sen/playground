using BookRecommenderApi.Data;
using BookRecommenderApi.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookRecommenderApi
{
    public static class WebApplicationExtensions
    {
        public static async Task EnsureDatabaseMigratedAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
        }

        public static WebApplication MapAppEndpoints(this WebApplication app)
        {
            app.MapOpenApi();

            Endpoints.Auth.Map(app);
            Endpoints.Books.Map(app);
            Endpoints.MyBooks.Map(app);
            Endpoints.Recommendations.Map(app);

            return app;
        }
    }
}
