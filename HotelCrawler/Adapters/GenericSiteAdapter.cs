using HtmlAgilityPack;
using HotelCrawler.Configuration;
using HotelCrawler.Models;
using HotelCrawler.Services;
using HotelCrawler.Utilities;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace HotelCrawler.Adapters;

/// <summary>
/// Generic site adapter that works with configuration-based selectors.
/// </summary>
public class GenericSiteAdapter : BaseSiteAdapter
{
    public override string Name => "Generic";

    private readonly HttpClientService _httpClient;
    private readonly HtmlParsingService _htmlParser;
    private readonly ILogger<GenericSiteAdapter> _logger;

    public GenericSiteAdapter(
        HttpClientService httpClient,
        HtmlParsingService htmlParser,
        ILogger<GenericSiteAdapter> logger)
    {
        _httpClient = httpClient;
        _htmlParser = htmlParser;
        _logger = logger;
    }

    public override bool CanHandle(SiteConfiguration config)
    {
        // Generic adapter can handle any configuration without a specific adapter type
        return string.IsNullOrEmpty(config.AdapterType) || config.AdapterType == "Generic";
    }

    public override async Task<HotelSearchResult> CrawlAsync(CrawlRequest request)
    {
        var result = new HotelSearchResult
        {
            SourceSite = request.SiteName,
            CheckInDate = request.CheckInDate,
            CheckOutDate = request.CheckOutDate,
            GuestCount = request.NumberOfGuests
        };

        try
        {
            if (string.IsNullOrEmpty(request.Url))
            {
                result.Status = CrawlStatus.Failed;
                result.ErrorMessage = "URL is required";
                return result;
            }

            // Fetch HTML
            var fetchResult = await _httpClient.FetchHtmlAsync(
                request.Url,
                maxRetries: 3);

            if (!fetchResult.Success)
            {
                result.Status = CrawlStatus.Failed;
                result.ErrorMessage = fetchResult.ErrorMessage;
                _logger.LogError("Failed to fetch {0}: {1}", request.Url, fetchResult.ErrorMessage);
                return result;
            }

            var htmlContent = fetchResult.Content;

            // Get configuration
            var config = request.ConfigurationName != null
                ? SiteConfigurationCache.GetConfiguration(request.ConfigurationName)
                : null;

            if (config == null)
            {
                // Try to auto-detect configuration from URL
                _logger.LogInformation("No configuration found, attempting to auto-detect selectors");
                result = await ParseWithAutoDetectionAsync(htmlContent, result);
            }
            else
            {
                result = await ParseWithConfigurationAsync(htmlContent, config, result);
            }

            result.Status = result.Rooms.Count > 0 ? CrawlStatus.Success : CrawlStatus.NotFound;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error crawling {0}", request.Url);
            result.Status = CrawlStatus.Failed;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    private async Task<HotelSearchResult> ParseWithConfigurationAsync(
        string htmlContent,
        SiteConfiguration config,
        HotelSearchResult result)
    {
        try
        {
            var doc = _htmlParser.LoadHtml(htmlContent);

            // Extract hotel metadata
            if (config.HotelFieldMappings.Any())
            {
                ExtractHotelMetadata(doc, config, result);
            }

            // Extract rooms
            if (config.RoomContainerSelector != null)
            {
                var roomNodes = _htmlParser.ExtractRoomNodes(doc, config.RoomContainerSelector);

                foreach (var roomNode in roomNodes)
                {
                    var room = new Room();

                    foreach (var fieldMapping in config.RoomFieldMappings)
                    {
                        var value = _htmlParser.ExtractFieldValue(roomNode, fieldMapping);
                        if (string.IsNullOrEmpty(value))
                            continue;

                        // Set the appropriate property based on field name
                        SetRoomProperty(room, fieldMapping.FieldName, value, fieldMapping.DataType);
                    }

                    if (!string.IsNullOrEmpty(room.RoomType) || room.Price.HasValue)
                    {
                        result.Rooms.Add(room);
                    }
                }
            }

            _logger.LogInformation("Extracted {0} rooms from HTML", result.Rooms.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing with configuration");
        }

        return result;
    }

    private async Task<HotelSearchResult> ParseWithAutoDetectionAsync(
        string htmlContent,
        HotelSearchResult result)
    {
        try
        {
            var doc = _htmlParser.LoadHtml(htmlContent);

            // Auto-detect potential hotel name from title or header
            var titleNode = doc.DocumentNode.SelectSingleNode("//title");
            if (titleNode != null)
            {
                result.HotelName = System.Net.WebUtility.HtmlDecode(titleNode.InnerText)?.Trim();
            }

            // Try to detect common price patterns
            var pricePattern = @"(?:€|USD|GBP|\$)?[\s]*(\d+[.,]\d{2}|\d+)";
            var potentialPriceNodes = doc.DocumentNode.SelectNodes("//*[contains(text(), '$') or contains(text(), '€') or contains(text(), 'GBP')]");

            if (potentialPriceNodes?.Any() == true)
            {
                // Look for room-like containers (usually divs with class containing 'room', 'card', etc.)
                var roomContainers = doc.DocumentNode.SelectNodes(
                    "//*[contains(@class, 'room') or contains(@class, 'card') or contains(@class, 'offer')]");

                if (roomContainers != null && roomContainers.Count > 0)
                {
                    foreach (var container in roomContainers)
                    {
                        var room = ParseRoomFromNode(container, pricePattern);
                        if (room != null && (!string.IsNullOrEmpty(room.RoomType) || room.Price.HasValue))
                        {
                            result.Rooms.Add(room);
                        }
                    }
                }
            }

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error with auto-detection");
        }

        return result;
    }

    private Room? ParseRoomFromNode(HtmlNode node, string pricePattern)
    {
        try
        {
            var room = new Room();

            // Try to extract room type from common patterns
            var roomTypePatterns = new[] { "//h2", "//h3", "//span[@class*='type']", "//div[@class*='name']" };
            foreach (var xpath in roomTypePatterns)
            {
                var typeNode = node.SelectSingleNode(xpath);
                if (typeNode != null)
                {
                    room.RoomType = typeNode.InnerText?.Trim();
                    if (!string.IsNullOrEmpty(room.RoomType))
                        break;
                }
            }

            // Try to extract price
            var text = node.InnerText;
            var priceMatch = System.Text.RegularExpressions.Regex.Match(text, pricePattern);
            if (priceMatch.Success && decimal.TryParse(
                priceMatch.Groups[1].Value.Replace(',', '.'),
                out var price))
            {
                room.Price = price;
            }

            return room;
        }
        catch
        {
            return null;
        }
    }

    private void ExtractHotelMetadata(HtmlDocument doc, SiteConfiguration config, HotelSearchResult result)
    {
        foreach (var fieldMapping in config.HotelFieldMappings)
        {
            var value = _htmlParser.ExtractValue(doc, fieldMapping.Selector);
            if (!string.IsNullOrEmpty(value))
            {
                SetHotelProperty(result, fieldMapping.FieldName, value);
            }
        }
    }

    private void SetRoomProperty(Room room, string? fieldName, string value, string? dataType = "string")
    {
        if (string.IsNullOrEmpty(fieldName))
            return;

        try
        {
            switch (fieldName.ToLower())
            {
                case "roomtype":
                case "type":
                    room.RoomType = value;
                    break;
                case "price":
                case "nightly":
                    if (decimal.TryParse(value.Replace("$", "").Replace("€", "").Replace(",", "."), out var price))
                        room.Price = price;
                    break;
                case "currency":
                    room.Currency = value;
                    break;
                case "totalprice":
                    if (decimal.TryParse(value.Replace("$", "").Replace("€", "").Replace(",", "."), out var totalPrice))
                        room.TotalPrice = totalPrice;
                    break;
                case "capacity":
                    if (int.TryParse(value, out var capacity))
                        room.Capacity = capacity;
                    break;
                case "description":
                    room.Description = value;
                    break;
                case "cancellationpolicy":
                    room.CancellationPolicy = value;
                    break;
                case "notes":
                    room.Notes = value;
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error setting room property {0}", fieldName);
        }
    }

    private void SetHotelProperty(HotelSearchResult result, string? fieldName, string value)
    {
        if (string.IsNullOrEmpty(fieldName))
            return;

        switch (fieldName.ToLower())
        {
            case "hotelname":
            case "name":
                result.HotelName = value;
                break;
            case "city":
                result.City = value;
                break;
            case "country":
                result.Country = value;
                break;
            case "address":
                result.Address = value;
                break;
            case "starrating":
            case "rating":
                if (decimal.TryParse(value, out var rating))
                    result.StarRating = rating;
                break;
        }
    }
}
