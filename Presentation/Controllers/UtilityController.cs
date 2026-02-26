using Microsoft.AspNetCore.Mvc;
using RateLimiting.ApiKey.Application.Contracts;
using RateLimiting.ApiKey.Application.Services;

namespace RateLimiting.ApiKey.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UtilityController : ControllerBase
{
    private readonly IRequestUsageTracker _usageTracker;

    public UtilityController(IRequestUsageTracker usageTracker)
    {
        _usageTracker = usageTracker;
    }

    [HttpGet("time")]
    public IActionResult GetServerTime()
    {
        return Ok(new
        {
            ServerTimeUtc = DateTimeOffset.UtcNow,
            Message = "This endpoint is protected by API key and rate limiting."
        });
    }

    [HttpGet("slow")]
    public async Task<IActionResult> Slow(CancellationToken cancellationToken)
    {
        await Task.Delay(2000, cancellationToken);
        return Ok(new
        {
            Message = "Simulated slow endpoint completed."
        });
    }

    [HttpGet("echo/{value}")]
    public IActionResult Echo(string value)
    {
        return Ok(new
        {
            Value = value,
            Length = value.Length
        });
    }

    [HttpPost("echo-batch")]
    public IActionResult EchoBatch([FromBody] EchoBatchRequest request)
    {
        if (request.Values is null || request.Values.Count == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid values",
                Detail = "At least one value is required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var items = request.Values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select((value, index) =>
            {
                var trimmed = value.Trim();
                var transformed = request.Uppercase ? trimmed.ToUpperInvariant() : trimmed;

                return new
                {
                    Index = index,
                    Original = trimmed,
                    Transformed = transformed,
                    Length = trimmed.Length
                };
            })
            .ToList();

        if (items.Count == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid values",
                Detail = "All provided values are empty.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        return Ok(new
        {
            Count = items.Count,
            Uppercase = request.Uppercase,
            Items = items
        });
    }

    [HttpGet("usage")]
    public IActionResult GetUsage([FromQuery] int top = 5)
    {
        var clientId = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var snapshot = _usageTracker.GetSnapshot(clientId, top);
        return Ok(snapshot);
    }
}
