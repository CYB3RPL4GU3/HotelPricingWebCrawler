using HotelCrawler.Adapters;
using HotelCrawler.Configuration;
using HotelCrawler.Models;
using HotelCrawler.Services;
using HotelCrawler.Utilities;
using Microsoft.Extensions.Logging;

namespace HotelCrawler.Core;

/// <summary>
/// Main crawler service that orchestrates the crawling process.
/// </summary>
public class CrawlerService
{
    private readonly HotelCrawler.Configuration.ConfigurationManager _configManager;
    private readonly HttpClientService _httpClient;
    private readonly HtmlParsingService _htmlParser;
    private readonly ILogger<CrawlerService> _logger;
    private readonly List<ISiteAdapter> _adapters;

    public CrawlerService(
        HotelCrawler.Configuration.ConfigurationManager configManager,
        HttpClientService httpClient,
        HtmlParsingService htmlParser,
        ILogger<CrawlerService> logger)
    {
        _configManager = configManager;
        _httpClient = httpClient;
        _htmlParser = htmlParser;
        _logger = logger;
        _adapters = new();
    }

    /// <summary>
    /// Register a site adapter.
    /// </summary>
    public void RegisterAdapter(ISiteAdapter adapter)
    {
        _adapters.Add(adapter);
        _logger.LogInformation("Registered adapter: {0}", adapter.Name);
    }

    /// <summary>
    /// Crawl hotel pricing using the provided request.
    /// </summary>
    public async Task<HotelSearchResult> CrawlAsync(CrawlRequest request)
    {
        _logger.LogInformation("Starting crawl for: {0}", request.Url ?? request.SiteName);

        try
        {
            // Preprocess the request
            request = await PreprocessRequestAsync(request);

            // Find appropriate adapter
            var adapter = await SelectAdapterAsync(request);

            if (adapter == null)
            {
                _logger.LogWarning("No adapter found for: {0}", request.SiteName);
                return new HotelSearchResult
                {
                    Status = CrawlStatus.InvalidConfiguration,
                    ErrorMessage = "No suitable adapter found for this site"
                };
            }

            // Preprocess with adapter
            request = await adapter.PreprocessAsync(request);

            // Crawl
            var result = await adapter.CrawlAsync(request);

            // Postprocess with adapter
            result = await adapter.PostprocessAsync(result);

            // Postprocess result
            result = await PostprocessResultAsync(result);

            _logger.LogInformation("Crawl completed. Found {0} rooms", result.Rooms.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during crawl");
            return new HotelSearchResult
            {
                Status = CrawlStatus.Failed,
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task<CrawlRequest> PreprocessRequestAsync(CrawlRequest request)
    {
        await Task.CompletedTask;
        
        // Set defaults
        if (request.NumberOfGuests == 0)
            request.NumberOfGuests = 1;
        if (request.NumberOfRooms == 0)
            request.NumberOfRooms = 1;
        if (request.TimeoutSeconds == 0)
            request.TimeoutSeconds = 30;

        return request;
    }

    private async Task<ISiteAdapter?> SelectAdapterAsync(CrawlRequest request)
    {
        // Get configuration if specified
        SiteConfiguration? config = null;
        if (!string.IsNullOrEmpty(request.ConfigurationName))
        {
            config = _configManager.GetSiteConfiguration(request.ConfigurationName);
            if (config == null && !string.IsNullOrEmpty(request.Url))
            {
                config = _configManager.GetSiteConfigurationByUrl(request.Url);
            }
        }

        // Look for adapter that can handle this configuration
        if (config != null)
        {
            var adapter = _adapters.FirstOrDefault(a => a.CanHandle(config));
            if (adapter != null)
            {
                _logger.LogInformation("Selected adapter: {0}", adapter.Name);
                return adapter;
            }
        }

        // Fall back to generic adapter
        var genericAdapter = _adapters.FirstOrDefault(a => a.Name == "Generic");
        if (genericAdapter != null)
        {
            _logger.LogInformation("Using generic adapter");
            return await Task.FromResult(genericAdapter);
        }

        return null;
    }

    private async Task<HotelSearchResult> PostprocessResultAsync(HotelSearchResult result)
    {
        await Task.CompletedTask;

        // Validate prices
        foreach (var room in result.Rooms)
        {
            // Remove invalid rooms
            if (room.Price.HasValue && room.Price <= 0)
                room.Price = null;

            if (room.TotalPrice.HasValue && room.TotalPrice <= 0)
                room.TotalPrice = null;
        }

        // Remove rooms with no pricing information
        result.Rooms = result.Rooms
            .Where(r => r.Price.HasValue || r.TotalPrice.HasValue || !string.IsNullOrEmpty(r.RoomType))
            .ToList();

        return result;
    }

    /// <summary>
    /// Crawl multiple URLs and return aggregated results.
    /// </summary>
    public async Task<List<HotelSearchResult>> CrawlMultipleAsync(List<CrawlRequest> requests)
    {
        var tasks = requests.Select(r => CrawlAsync(r)).ToList();
        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }
}
