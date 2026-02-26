using RateLimiting.ApiKey.Composition;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRateLimitingApi(builder.Configuration);

var app = builder.Build();
app.UseRateLimitingApi();

app.Run();
