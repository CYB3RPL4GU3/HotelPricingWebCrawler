# Hotel Pricing Web Crawler - .NET C#

A reusable, configuration-driven web crawler for extracting hotel room pricing information from various hotel websites. The crawler adapts to different website layouts and structures without requiring code changes.

## Features

- **Configuration-Based Selectors**: Define CSS selectors and XPath queries in JSON configuration files
- **Generic & Adaptive**: Works with multiple hotel websites through plugin-based adapters
- **Automatic Retry Logic**: Exponential backoff with configurable retry policies
- **User-Agent Rotation**: Automatic rotation of user agents to avoid detection
- **HTML Parsing**: Supports both CSS selectors and XPath queries
- **Field Mapping**: Map HTML elements to structured data fields with transformations
- **Error Handling**: Comprehensive error handling and logging
- **Fallback Selectors**: Define alternative selectors when primary ones fail
- **Rate Limiting**: Respect server load with configurable delays
- **Extensible Architecture**: Create custom adapters for site-specific logic

## Project Structure

```
HotelCrawler/
├── Models/
│   ├── Room.cs                  # Room data model
│   ├── HotelSearchResult.cs      # Search result model
│   └── CrawlRequest.cs          # Crawl request model
├── Services/
│   ├── HttpClientService.cs     # HTTP client with retry logic
│   └── HtmlParsingService.cs    # HTML parsing and extraction
├── Configuration/
│   ├── SiteConfiguration.cs     # Configuration models
│   └── ConfigurationManager.cs  # Configuration loading and management
├── Adapters/
│   ├── ISiteAdapter.cs          # Adapter interface
│   └── GenericSiteAdapter.cs    # Generic configuration-based adapter
├── Core/
│   └── CrawlerService.cs        # Main crawler orchestrator
├── Utilities/
│   └── SiteConfigurationCache.cs # Configuration cache
├── Program.cs                   # Entry point
└── HotelCrawler.csproj         # Project file
```

## Installation

### Prerequisites
- .NET 8.0 SDK or later
- Windows, Linux, or macOS

### Setup

1. Clone or download the project
2. Navigate to the project directory
3. Restore dependencies:
   ```bash
   dotnet restore
   ```

## Configuration

### Configuration File Format

Configurations are stored in JSON files in the `Configs/` directory. Each configuration defines selectors for a specific website.

#### Example Configuration Structure

```json
{
  "sites": [
    {
      "name": "BookingCom",
      "urlPattern": "booking\\.com",
      "baseUrl": "https://www.booking.com",
      "requiresJavaScript": true,
      "roomContainerSelector": {
        "cssSelector": ".room_block",
        "extractText": true,
        "isOptional": false
      },
      "roomFieldMappings": [
        {
          "fieldName": "RoomType",
          "selector": {
            "cssSelector": ".room_name",
            "extractText": true
          },
          "dataType": "string"
        },
        {
          "fieldName": "Price",
          "selector": {
            "cssSelector": ".price",
            "extractText": true,
            "regexPattern": "([0-9.]+)"
          },
          "dataType": "decimal"
        }
      ]
    }
  ]
}
```

### Key Configuration Properties

#### SiteConfiguration
- `name`: Unique identifier for the configuration
- `urlPattern`: Regex pattern to match URLs this config applies to
- `baseUrl`: Base URL of the website
- `roomContainerSelector`: Selector to find individual room elements
- `roomFieldMappings`: Array of field mappings for room data
- `hotelFieldMappings`: Array of field mappings for hotel metadata
- `requiresJavaScript`: Whether JavaScript execution is needed
- `waitTimeMs`: Wait time before scraping (for JS rendering)
- `customHeaders`: Custom HTTP headers
- `adapterType`: Adapter class to use (or "Generic")

#### SelectorConfig
- `cssSelector`: CSS selector for finding elements
- `xpath`: XPath query (alternative to cssSelector)
- `attribute`: HTML attribute to extract (if not extracting text)
- `extractText`: Whether to extract inner text (default: true)
- `regexPattern`: Optional regex to extract/validate value
- `index`: Index of matched element if multiple (0-based)
- `isOptional`: Whether missing element should cause failure
- `fallbackSelectors`: Array of alternative selectors

#### FieldMapping
- `fieldName`: Target property name (e.g., "Price", "RoomType")
- `selector`: SelectorConfig for finding the field
- `dataType`: Data type for conversion ("string", "decimal", "int")
- `trimPrefix`: Prefix to remove from value
- `trimSuffix`: Suffix to remove from value
- `replaceCharacter`: Character to replace
- `replaceWith`: Replacement value

## Usage

### Basic Usage

```csharp
// Setup DI and services
var services = new ServiceCollection();
services.AddLogging(builder => builder.AddConsole());
services.AddSingleton<HttpClientService>();
services.AddSingleton<HtmlParsingService>();
services.AddSingleton<ConfigurationManager>();
services.AddSingleton<CrawlerService>();

var serviceProvider = services.BuildServiceProvider();
var crawler = serviceProvider.GetRequiredService<CrawlerService>();

// Register adapters
var httpClient = serviceProvider.GetRequiredService<HttpClientService>();
var htmlParser = serviceProvider.GetRequiredService<HtmlParsingService>();
var logger = serviceProvider.GetRequiredService<ILogger<GenericSiteAdapter>>();
crawler.RegisterAdapter(new GenericSiteAdapter(httpClient, htmlParser, logger));

// Create crawl request
var request = new CrawlRequest
{
    Url = "https://www.example-hotel.com/rooms",
    SiteName = "ExampleHotel",
    ConfigurationName = "BookingCom",
    CheckInDate = DateTime.Now.AddDays(1),
    CheckOutDate = DateTime.Now.AddDays(3),
    NumberOfGuests = 2
};

// Execute crawl
var result = await crawler.CrawlAsync(request);

// Access results
Console.WriteLine($"Status: {result.Status}");
Console.WriteLine($"Rooms found: {result.Rooms.Count}");

foreach (var room in result.Rooms)
{
    Console.WriteLine($"  - {room.RoomType}: ${room.Price} {room.Currency}");
}
```

### Multiple URL Crawling

```csharp
var requests = new List<CrawlRequest>
{
    new CrawlRequest { Url = "https://hotel1.com/rooms", ... },
    new CrawlRequest { Url = "https://hotel2.com/rooms", ... },
    new CrawlRequest { Url = "https://hotel3.com/rooms", ... }
};

var results = await crawler.CrawlMultipleAsync(requests);
```

### Creating a Custom Adapter

```csharp
public class CustomHotelAdapter : BaseSiteAdapter
{
    public override string Name => "CustomHotel";
    
    private readonly HttpClientService _httpClient;
    private readonly HtmlParsingService _htmlParser;
    
    public CustomHotelAdapter(HttpClientService httpClient, HtmlParsingService htmlParser)
    {
        _httpClient = httpClient;
        _htmlParser = htmlParser;
    }
    
    public override bool CanHandle(SiteConfiguration config)
    {
        return config.AdapterType == "CustomHotel";
    }
    
    public override async Task<HotelSearchResult> CrawlAsync(CrawlRequest request)
    {
        // Custom crawling logic
        var result = new HotelSearchResult { ... };
        return result;
    }
}

// Register the adapter
crawler.RegisterAdapter(new CustomHotelAdapter(httpClient, htmlParser));
```

## Building and Running

### Build
```bash
dotnet build
```

### Run
```bash
dotnet run
```

### Debug
```bash
dotnet build --configuration Debug
dotnet run --configuration Debug
```

## NuGet Dependencies

- **HtmlAgilityPack** 1.11.61 - HTML parsing
- **AngleSharp** 1.1.1 - HTML5 parser
- **Microsoft.Extensions.Configuration** 8.0.0 - Configuration management
- **Microsoft.Extensions.DependencyInjection** 8.0.0 - Dependency injection
- **Microsoft.Extensions.Logging** 8.0.0 - Logging framework
- **Polly** 8.2.0 - Resilience and transient fault handling
- **System.Text.Json** 8.0.0 - JSON serialization

## Data Models

### Room
Represents a single hotel room with pricing and availability information.

**Properties:**
- `RoomId`: Unique identifier
- `RoomType`: Room name/type (e.g., "Deluxe Double")
- `Description`: Room amenities/features
- `Capacity`: Number of guests
- `Price`: Price per night
- `Currency`: Currency code (USD, EUR, etc.)
- `TotalPrice`: Total price for stay
- `IsAvailable`: Availability status
- `OriginalPrice`: Pre-discount price
- `DiscountPercentage`: Discount amount
- `TaxesAndFees`: Additional charges
- `IncludesBreakfast`: Breakfast inclusion
- `CancellationPolicy`: Policy details
- `Notes`: Additional information
- `RetrievedAt`: Timestamp

### HotelSearchResult
Aggregates search results with multiple rooms.

**Properties:**
- `HotelId`: Hotel identifier
- `HotelName`: Hotel name
- `HotelUrl`: Hotel website
- `CheckInDate`: Check-in date
- `CheckOutDate`: Check-out date
- `NumberOfNights`: Calculated from dates
- `GuestCount`: Number of guests
- `City`: Hotel city
- `Country`: Hotel country
- `Address`: Hotel address
- `StarRating`: Hotel rating
- `Rooms`: List of available rooms
- `SourceSite`: Crawled website name
- `SearchedAt`: Search timestamp
- `Status`: Crawl status
- `ErrorMessage`: Error details

### CrawlRequest
Input for a crawl operation.

**Properties:**
- `Url`: URL to crawl
- `SiteName`: Website identifier
- `ConfigurationName`: Config to use
- `CheckInDate`: Check-in date
- `CheckOutDate`: Check-out date
- `NumberOfGuests`: Guest count
- `NumberOfRooms`: Room count
- `TimeoutSeconds`: Request timeout
- `ExecuteJavaScript`: Enable JS execution
- `AdditionalParameters`: Custom parameters

## Selector Strategies

### CSS Selector Examples
- `.room`: Elements with class "room"
- `#mainContent`: Element with ID "mainContent"
- `div.price`: Div elements with class "price"
- `[data-room]`: Elements with data-room attribute
- `.card:nth-child(2)`: Second element with class "card"

### XPath Examples
- `//div[@class='room']`: Divs with room class
- `//span[contains(text(), 'Price')]`: Spans containing "Price"
- `//div[@id='rooms']//article`: Article elements under rooms div
- `//input[@type='checkbox']/@value`: Value attribute of checkboxes

### Regex Patterns
- `(\d+)`: Extract numbers
- `\$([\d.]+)`: Extract dollar amounts
- `([A-Z]{3})`: Extract currency codes
- `(\w+\s\w+)`: Extract two words

## Advanced Features

### Automatic Fallback Selectors
Define multiple selectors to try if the primary one fails:

```json
{
  "selector": {
    "cssSelector": ".primary",
    "fallbackSelectors": [
      { "cssSelector": ".secondary" },
      { "xpath": "//div[@class='tertiary']" }
    ]
  }
}
```

### Text Transformations
Clean extracted values before parsing:

```json
{
  "fieldName": "Price",
  "trimPrefix": "$",
  "trimSuffix": "/night",
  "replaceCharacter": ",",
  "replaceWith": ""
}
```

### Regex Extraction
Extract specific patterns from text:

```json
{
  "regexPattern": "\\$(\\d+\\.\\d{2})"  // Extract price from "$99.99 per night"
}
```

## Troubleshooting

### Configuration Not Found
- Ensure JSON files are in the `Configs/` directory
- Verify URL pattern regex matches your target URL
- Check for typos in configuration names

### No Rooms Extracted
- Verify CSS selectors are correct (use browser DevTools)
- Check if website uses JavaScript rendering (set `requiresJavaScript: true`)
- Try alternative selectors or XPath queries
- Add fallback selectors for flexibility

### HTTP Errors
- Check network connectivity
- Verify URL is correct and accessible
- Examine custom headers in configuration
- Check rate limiting (HTTP 429 responses)

### Timeout Issues
- Increase `timeoutSeconds` in CrawlRequest
- Check website responsiveness
- Verify internet connection speed
- Try different time of day

## Performance Considerations

1. **Caching**: Enable result caching to reduce repeated crawls
2. **Rate Limiting**: Respect website rate limits with appropriate delays
3. **Batch Processing**: Use `CrawlMultipleAsync` for parallel requests
4. **Resource Management**: Dispose HttpClient properly
5. **Selector Optimization**: Use efficient CSS selectors over XPath when possible

## Contributing

To add support for a new hotel website:

1. Create a configuration JSON file with appropriate selectors
2. Test selectors using browser DevTools
3. Add to `Configs/` directory
4. Document any special requirements
5. Test with actual website data

## License

This project is provided as-is for educational and commercial use.

## Support

For issues, feature requests, or questions:
1. Check the configuration examples
2. Review selector patterns in browser DevTools
3. Enable debug logging for troubleshooting
4. Verify website structure hasn't changed

---

**Version**: 1.0
**Last Updated**: November 2025
