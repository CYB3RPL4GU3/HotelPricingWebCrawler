namespace HotelCrawler.Models;

/// <summary>
/// Represents the result of a hotel search with available rooms.
/// </summary>
public class HotelSearchResult
{
    /// <summary>
    /// Unique identifier for the hotel.
    /// </summary>
    public string? HotelId { get; set; }

    /// <summary>
    /// Name of the hotel.
    /// </summary>
    public string? HotelName { get; set; }

    /// <summary>
    /// Hotel's website URL.
    /// </summary>
    public string? HotelUrl { get; set; }

    /// <summary>
    /// Check-in date for the search.
    /// </summary>
    public DateTime CheckInDate { get; set; }

    /// <summary>
    /// Check-out date for the search.
    /// </summary>
    public DateTime CheckOutDate { get; set; }

    /// <summary>
    /// Number of nights being searched.
    /// </summary>
    public int NumberOfNights => (CheckOutDate - CheckInDate).Days;

    /// <summary>
    /// Number of guests.
    /// </summary>
    public int GuestCount { get; set; }

    /// <summary>
    /// City where the hotel is located.
    /// </summary>
    public string? City { get; set; }

    /// <summary>
    /// Country where the hotel is located.
    /// </summary>
    public string? Country { get; set; }

    /// <summary>
    /// Hotel address.
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// Star rating of the hotel.
    /// </summary>
    public decimal? StarRating { get; set; }

    /// <summary>
    /// List of available rooms for this search.
    /// </summary>
    public List<Room> Rooms { get; set; } = new();

    /// <summary>
    /// Source website that was crawled.
    /// </summary>
    public string? SourceSite { get; set; }

    /// <summary>
    /// Timestamp when the search was performed.
    /// </summary>
    public DateTime SearchedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Status of the crawl operation.
    /// </summary>
    public CrawlStatus Status { get; set; } = CrawlStatus.Success;

    /// <summary>
    /// Error message if crawl failed.
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Enum representing the status of a crawl operation.
/// </summary>
public enum CrawlStatus
{
    Success,
    PartialSuccess,
    Failed,
    NotFound,
    Timeout,
    RateLimited,
    InvalidConfiguration
}
