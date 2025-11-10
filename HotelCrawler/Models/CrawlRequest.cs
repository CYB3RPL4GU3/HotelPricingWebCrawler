namespace HotelCrawler.Models;

/// <summary>
/// Represents a request to crawl hotel pricing information.
/// </summary>
public class CrawlRequest
{
    /// <summary>
    /// URL of the hotel or search page to crawl.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Name or identifier of the hotel/website being crawled.
    /// </summary>
    public string? SiteName { get; set; }

    /// <summary>
    /// Configuration name to use for this crawl (must exist in configuration system).
    /// </summary>
    public string? ConfigurationName { get; set; }

    /// <summary>
    /// Check-in date for the search.
    /// </summary>
    public DateTime CheckInDate { get; set; }

    /// <summary>
    /// Check-out date for the search.
    /// </summary>
    public DateTime CheckOutDate { get; set; }

    /// <summary>
    /// Number of guests.
    /// </summary>
    public int NumberOfGuests { get; set; } = 1;

    /// <summary>
    /// Number of rooms to search for.
    /// </summary>
    public int NumberOfRooms { get; set; } = 1;

    /// <summary>
    /// Maximum time to wait for page load (in seconds).
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Whether to execute JavaScript before scraping.
    /// </summary>
    public bool ExecuteJavaScript { get; set; } = false;

    /// <summary>
    /// Additional parameters to pass to the site adapter.
    /// </summary>
    public Dictionary<string, object> AdditionalParameters { get; set; } = new();
}
