# Rate Limiting and API Key

ASP.NET Core API sample combining request throttling and API-key protection.

## Features
- API key validation from `X-Api-Key` header.
- Fixed-window per-IP rate limiting (`5 requests / 10 seconds`).
- Structured `429` response for rejected requests.
- Startup validation for API key configuration.
- Health endpoint: `GET /health`.

## Endpoints
- `GET /api/utility/time`
- `GET /api/utility/slow`
- `GET /api/utility/echo/{value}`

## Run
```bash
dotnet run --project src/RateLimiting-And-ApiKey/RateLimiting.ApiKey.csproj
```

## Sample Request
```bash
curl "<BASE_URL>/api/utility/time" -H "X-Api-Key: my-resume-demo-key"
```

## Key Files
- `Program.cs`
- `Middleware/ApiKeyMiddleware.cs`
- `Controllers/UtilityController.cs`
