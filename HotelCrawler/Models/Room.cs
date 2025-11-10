namespace HotelCrawler.Models;

/// <summary>
/// Represents a hotel room with pricing and availability information.
/// </summary>
public class Room
{
    /// <summary>
    /// Unique identifier for the room.
    /// </summary>
    public string? RoomId { get; set; }

    /// <summary>
    /// Name or type of the room (e.g., "Deluxe Double", "Standard Twin").
    /// </summary>
    public string? RoomType { get; set; }

    /// <summary>
    /// Description of the room amenities and features.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Number of guests the room can accommodate.
    /// </summary>
    public int Capacity { get; set; }

    /// <summary>
    /// Price per night.
    /// </summary>
    public decimal? Price { get; set; }

    /// <summary>
    /// Currency code (e.g., "USD", "EUR", "GBP").
    /// </summary>
    public string? Currency { get; set; }

    /// <summary>
    /// Total price for the stay (if applicable).
    /// </summary>
    public decimal? TotalPrice { get; set; }

    /// <summary>
    /// Indicates if the room is available.
    /// </summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>
    /// Original price before discounts (if applicable).
    /// </summary>
    public decimal? OriginalPrice { get; set; }

    /// <summary>
    /// Discount percentage applied (if applicable).
    /// </summary>
    public decimal? DiscountPercentage { get; set; }

    /// <summary>
    /// Taxes and fees amount.
    /// </summary>
    public decimal? TaxesAndFees { get; set; }

    /// <summary>
    /// Breakfast inclusion status.
    /// </summary>
    public bool IncludesBreakfast { get; set; }

    /// <summary>
    /// Cancellation policy information.
    /// </summary>
    public string? CancellationPolicy { get; set; }

    /// <summary>
    /// Additional notes or special offers.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Timestamp when this data was retrieved.
    /// </summary>
    public DateTime RetrievedAt { get; set; } = DateTime.UtcNow;
}
