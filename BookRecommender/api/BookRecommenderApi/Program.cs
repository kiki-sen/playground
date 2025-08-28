using BookRecommenderApi;
using BookRecommenderApi.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AppJwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection("CORS"));
builder.Services.AddAppInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddAppServices(); 

var app = builder.Build();

await app.EnsureDatabaseMigratedAsync();

app.UseExceptionHandler();          
app.UseHsts();

app.UseCors(CorsOptions.PolicyName);
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/api/health");
app.MapAppEndpoints();              

app.Run();
