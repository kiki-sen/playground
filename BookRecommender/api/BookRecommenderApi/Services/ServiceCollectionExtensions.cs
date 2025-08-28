using System.Text;
using BookRecommenderApi.Data;
using BookRecommenderApi.Options;
using BookRecommenderApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Diagnostics;

namespace BookRecommenderApi;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAppInfrastructure(
        this IServiceCollection services, IConfiguration config, IHostEnvironment env)
    {
        // ---- DbContext
        var cs = config.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (env.IsDevelopment())
                throw new InvalidOperationException("Missing connection string 'DefaultConnection'.");
            cs = "Host=postgres;Database=bookrecommender;Username=postgres;Password=postgres";
        }
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(cs));

        // ---- CORS (read from options or fallback)
        var corsOptions = config.GetSection("CORS").Get<CorsOptions>() ?? new CorsOptions();
        services.AddCors(o =>
        {
            o.AddPolicy(CorsOptions.PolicyName, p =>
                p.WithOrigins(corsOptions.AllowedOrigins)
                 .AllowAnyHeader()
                 .AllowAnyMethod()
                 .AllowCredentials());
        });

        // ---- AuthN/Z (JWT)
        // you can still bind strongly-typed options for general use
        services.Configure<AppJwtOptions>(config.GetSection("Jwt"));

        // read values for the JWT bearer setup
        var jwt = config.GetSection("Jwt").Get<AppJwtOptions>() ?? new AppJwtOptions();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();

        services.AddHealthChecks();

        services.AddOpenApi();

        services.AddProblemDetails();
        services.AddExceptionHandler(options =>
        {
            
        });

        return services;
    }

    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IBookRecommendationService, BookRecommendationService>();
        return services;
    }
}
