using HotelCrawler.Core;
using HotelCrawler.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelCrawler.Controllers;

/// <summary>
/// API controller for hotel web crawling operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CrawlerController : ControllerBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CrawlerController> _logger;

    public CrawlerController(IServiceProvider serviceProvider, ILogger<CrawlerController> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    private CrawlerService GetCrawlerService()
    {
        // Get crawler from service locator pattern
        return _serviceProvider.GetRequiredService<Func<CrawlerService>>()?.Invoke()
            ?? throw new InvalidOperationException("Crawler service not available");
    }

    /// <summary>
    /// Crawl a single hotel website for room pricing and availability
    /// </summary>
    /// <param name="request">The crawl request containing URL, dates, and configuration</param>
    /// <returns>Hotel search result with room information</returns>
    [HttpPost("crawl")]
    public async Task<ActionResult<HotelSearchResult>> Crawl([FromBody] CrawlRequest request)
    {
        try
        {
            if (request == null)
            {
                return BadRequest(new ErrorResponse { Message = "Crawl request cannot be null" });
            }

            if (string.IsNullOrWhiteSpace(request.Url))
            {
                return BadRequest(new ErrorResponse { Message = "URL is required" });
            }

            _logger.LogInformation("Crawl request received for URL: {0}", request.Url);

            var crawler = GetCrawlerService();
            var result = await crawler.CrawlAsync(request);

            _logger.LogInformation("Crawl completed. Status: {0}, Rooms found: {1}", result.Status, result.Rooms.Count);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during crawl operation");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new ErrorResponse { Message = "An error occurred during crawling", Details = ex.Message });
        }
    }

    /// <summary>
    /// Crawl multiple hotel websites in parallel
    /// </summary>
    /// <param name="requests">Array of crawl requests</param>
    /// <returns>Array of hotel search results</returns>
    [HttpPost("crawl-multiple")]
    public async Task<ActionResult<HotelSearchResult[]>> CrawlMultiple([FromBody] CrawlRequest[] requests)
    {
        try
        {
            if (requests == null || requests.Length == 0)
            {
                return BadRequest(new ErrorResponse { Message = "At least one crawl request is required" });
            }

            if (requests.Any(r => string.IsNullOrWhiteSpace(r.Url)))
            {
                return BadRequest(new ErrorResponse { Message = "All requests must have a valid URL" });
            }

            _logger.LogInformation("Multiple crawl request received for {0} URLs", requests.Length);

            var crawler = GetCrawlerService();
            var results = await crawler.CrawlMultipleAsync(requests.ToList());

            _logger.LogInformation("Multiple crawl completed. Total requests: {0}", results.Count());

            return Ok(results.ToArray());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during multiple crawl operation");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse { Message = "An error occurred during crawling", Details = ex.Message });
        }
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    public ActionResult<HealthResponse> Health()
    {
        return Ok(new HealthResponse 
        { 
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Version = "1.0.0"
        });
    }
}

/// <summary>
/// Error response model
/// </summary>
public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
}

/// <summary>
/// Health check response model
/// </summary>
public class HealthResponse
{
    public string Status { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Version { get; set; } = string.Empty;
}
