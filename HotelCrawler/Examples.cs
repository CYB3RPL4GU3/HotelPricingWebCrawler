using HotelCrawler.Adapters;
using HotelCrawler.Configuration;
using HotelCrawler.Core;
using HotelCrawler.Models;
using HotelCrawler.Services;
using HotelCrawler.Utilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HotelCrawler.Examples;

/// <summary>
/// Example usage scenarios for the Hotel Pricing Web Crawler.
/// </summary>
public class CrawlerExamples
{
    /// <summary>
    /// Example 1: Basic single hotel crawl with configuration.
    /// </summary>
    public static async Task Example1_BasicCrawl()
    {
        Console.WriteLine("=== Example 1: Basic Hotel Crawl ===\n");

        var services = SetupServices();
        var crawler = services.GetRequiredService<CrawlerService>();
        RegisterAdapters(services, crawler);

        var request = new CrawlRequest
        {
            Url = "https://www.booking.com/hotel/us/new-york-palace.html",
            SiteName = "BookingCom",
            ConfigurationName = "BookingCom",
            CheckInDate = DateTime.Now.AddDays(7),
            CheckOutDate = DateTime.Now.AddDays(10),
            NumberOfGuests = 2,
            NumberOfRooms = 1,
            TimeoutSeconds = 30
        };

        var result = await crawler.CrawlAsync(request);
        DisplayResult(result);
    }

    /// <summary>
    /// Example 2: Crawl without configuration (auto-detection).
    /// </summary>
    public static async Task Example2_AutoDetectCrawl()
    {
        Console.WriteLine("=== Example 2: Auto-Detection Crawl ===\n");

        var services = SetupServices();
        var crawler = services.GetRequiredService<CrawlerService>();
        RegisterAdapters(services, crawler);

        var request = new CrawlRequest
        {
            Url = "https://www.example-hotel.com/availability",
            SiteName = "ExampleHotel",
            CheckInDate = DateTime.Now.AddDays(1),
            CheckOutDate = DateTime.Now.AddDays(3),
            NumberOfGuests = 1
            // ConfigurationName is null, so auto-detection will be used
        };

        var result = await crawler.CrawlAsync(request);
        DisplayResult(result);
    }

    /// <summary>
    /// Example 3: Batch crawling multiple hotels.
    /// </summary>
    public static async Task Example3_BatchCrawl()
    {
        Console.WriteLine("=== Example 3: Batch Crawling ===\n");

        var services = SetupServices();
        var crawler = services.GetRequiredService<CrawlerService>();
        RegisterAdapters(services, crawler);

        var requests = new List<CrawlRequest>
        {
            new CrawlRequest
            {
                Url = "https://www.booking.com/hotel/us/new-york-palace.html",
                SiteName = "BookingCom",
                ConfigurationName = "BookingCom",
                CheckInDate = DateTime.Now.AddDays(7),
                CheckOutDate = DateTime.Now.AddDays(10)
            },
            new CrawlRequest
            {
                Url = "https://www.airbnb.com/s/New-York/homes",
                SiteName = "AirbnbCom",
                ConfigurationName = "AirbnbCom",
                CheckInDate = DateTime.Now.AddDays(7),
                CheckOutDate = DateTime.Now.AddDays(10)
            },
            new CrawlRequest
            {
                Url = "https://www.another-hotel.com/rooms",
                SiteName = "AnotherHotel",
                CheckInDate = DateTime.Now.AddDays(7),
                CheckOutDate = DateTime.Now.AddDays(10)
            }
        };

        Console.WriteLine($"Crawling {requests.Count} hotels...\n");

        var results = await crawler.CrawlMultipleAsync(requests);

        foreach (var result in results)
        {
            Console.WriteLine($"\n--- {result.SourceSite} ---");
            DisplayResult(result);
        }
    }

    /// <summary>
    /// Example 4: Creating a custom site adapter.
    /// </summary>
    public static async Task Example4_CustomAdapter()
    {
        Console.WriteLine("=== Example 4: Custom Site Adapter ===\n");

        var services = SetupServices();
        var crawler = services.GetRequiredService<CrawlerService>();
        RegisterAdapters(services, crawler);

        // Register custom adapter
        var httpClient = services.GetRequiredService<HttpClientService>();
        var logger = services.GetRequiredService<ILogger<CustomPremiumHotelAdapter>>();
        var customAdapter = new CustomPremiumHotelAdapter(logger);
        crawler.RegisterAdapter(customAdapter);

        var request = new CrawlRequest
        {
            Url = "https://www.premium-hotel.com/luxury-suites",
            SiteName = "PremiumHotel",
            ConfigurationName = "PremiumHotel",
            CheckInDate = DateTime.Now.AddDays(30),
            CheckOutDate = DateTime.Now.AddDays(33),
            NumberOfGuests = 2
        };

        var result = await crawler.CrawlAsync(request);
        DisplayResult(result);
    }

    /// <summary>
    /// Example 5: Handling JavaScript-required sites.
    /// </summary>
    public static async Task Example5_JavaScriptRendering()
    {
        Console.WriteLine("=== Example 5: JavaScript Rendering Sites ===\n");

        var services = SetupServices();
        var crawler = services.GetRequiredService<CrawlerService>();
        RegisterAdapters(services, crawler);

        var request = new CrawlRequest
        {
            Url = "https://www.modern-hotel.com/rooms",
            SiteName = "ModernHotel",
            ConfigurationName = "ModernHotel",
            CheckInDate = DateTime.Now.AddDays(14),
            CheckOutDate = DateTime.Now.AddDays(16),
            ExecuteJavaScript = true,  // Enable JavaScript execution
            TimeoutSeconds = 45         // Longer timeout for JS rendering
        };

        var result = await crawler.CrawlAsync(request);
        DisplayResult(result);
    }

    /// <summary>
    /// Example 6: Error handling and resilience.
    /// </summary>
    public static async Task Example6_ErrorHandling()
    {
        Console.WriteLine("=== Example 6: Error Handling ===\n");

        var services = SetupServices();
        var crawler = services.GetRequiredService<CrawlerService>();
        RegisterAdapters(services, crawler);

        var requests = new List<CrawlRequest>
        {
            new CrawlRequest
            {
                Url = "https://invalid-url-that-does-not-exist.com",
                SiteName = "InvalidHotel"
            },
            new CrawlRequest
            {
                Url = null, // Missing URL
                SiteName = "NoUrlHotel"
            },
            new CrawlRequest
            {
                Url = "https://www.valid-hotel.com",
                SiteName = "ValidHotel"
            }
        };

        foreach (var request in requests)
        {
            Console.WriteLine($"\nCrawling: {request.SiteName}");
            var result = await crawler.CrawlAsync(request);
            
            if (result.Status == CrawlStatus.Success)
            {
                Console.WriteLine($"  ✓ Success: Found {result.Rooms.Count} rooms");
            }
            else
            {
                Console.WriteLine($"  ✗ Failed: {result.Status} - {result.ErrorMessage}");
            }
        }
    }

    /// <summary>
    /// Example 7: Data filtering and analysis.
    /// </summary>
    public static async Task Example7_DataAnalysis()
    {
        Console.WriteLine("=== Example 7: Data Analysis ===\n");

        var services = SetupServices();
        var crawler = services.GetRequiredService<CrawlerService>();
        RegisterAdapters(services, crawler);

        var request = new CrawlRequest
        {
            Url = "https://www.hotel-collection.com/search",
            SiteName = "HotelCollection",
            CheckInDate = DateTime.Now.AddDays(7),
            CheckOutDate = DateTime.Now.AddDays(10)
        };

        var result = await crawler.CrawlAsync(request);

        if (result.Rooms.Count == 0)
        {
            Console.WriteLine("No rooms found for analysis.");
            return;
        }

        // Calculate statistics
        var prices = result.Rooms.Where(r => r.Price.HasValue).Select(r => r.Price!.Value).ToList();
        
        Console.WriteLine($"Price Statistics:");
        Console.WriteLine($"  Average: ${prices.Average():F2}");
        Console.WriteLine($"  Min: ${prices.Min():F2}");
        Console.WriteLine($"  Max: ${prices.Max():F2}");
        Console.WriteLine($"  Count: {prices.Count}");

        // Group by room type
        var roomTypes = result.Rooms.GroupBy(r => r.RoomType);
        Console.WriteLine($"\nRooms by Type:");
        foreach (var group in roomTypes)
        {
            var avgPrice = group.Where(r => r.Price.HasValue).Average(r => r.Price!.Value);
            Console.WriteLine($"  {group.Key}: {group.Count()} rooms, Avg ${avgPrice:F2}");
        }

        // Find best deals
        var bestDeals = result.Rooms
            .Where(r => r.Price.HasValue && r.DiscountPercentage.HasValue)
            .OrderByDescending(r => r.DiscountPercentage)
            .Take(3);

        if (bestDeals.Any())
        {
            Console.WriteLine($"\nBest Deals:");
            foreach (var room in bestDeals)
            {
                Console.WriteLine($"  {room.RoomType}: {room.DiscountPercentage}% off - ${room.Price}");
            }
        }
    }

    // Helper methods

    private static ServiceProvider SetupServices()
    {
        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        services.AddSingleton<HttpClientService>();
        services.AddSingleton<HtmlParsingService>();
        services.AddSingleton<HotelCrawler.Configuration.ConfigurationManager>();
        services.AddSingleton<CrawlerService>();

        return services.BuildServiceProvider();
    }

    private static void RegisterAdapters(ServiceProvider services, CrawlerService crawler)
    {
        var httpClient = services.GetRequiredService<HttpClientService>();
        var htmlParser = services.GetRequiredService<HtmlParsingService>();
        var logger = services.GetRequiredService<ILogger<GenericSiteAdapter>>();

        crawler.RegisterAdapter(new GenericSiteAdapter(httpClient, htmlParser, logger));
    }

    private static void DisplayResult(HotelSearchResult result)
    {
        Console.WriteLine($"Status: {result.Status}");
        if (!string.IsNullOrEmpty(result.ErrorMessage))
            Console.WriteLine($"Error: {result.ErrorMessage}");

        if (string.IsNullOrEmpty(result.HotelName))
            Console.WriteLine($"Hotel: {result.HotelName}");

        Console.WriteLine($"Check-in: {result.CheckInDate:yyyy-MM-dd}");
        Console.WriteLine($"Check-out: {result.CheckOutDate:yyyy-MM-dd}");
        Console.WriteLine($"Nights: {result.NumberOfNights}");
        Console.WriteLine($"Guests: {result.GuestCount}");
        Console.WriteLine($"Rooms Found: {result.Rooms.Count}");

        if (result.Rooms.Count > 0)
        {
            Console.WriteLine("\nAvailable Rooms:");
            foreach (var room in result.Rooms.Take(5)) // Show first 5
            {
                Console.WriteLine($"  - {room.RoomType}");
                if (room.Price.HasValue)
                    Console.WriteLine($"    Price: ${room.Price} {room.Currency}/night");
                if (room.TotalPrice.HasValue)
                    Console.WriteLine($"    Total: ${room.TotalPrice}");
                if (!string.IsNullOrEmpty(room.Description))
                    Console.WriteLine($"    Description: {room.Description}");
            }

            if (result.Rooms.Count > 5)
                Console.WriteLine($"  ... and {result.Rooms.Count - 5} more rooms");
        }
    }

    /// <summary>
    /// Example custom adapter for premium hotels.
    /// </summary>
    private class CustomPremiumHotelAdapter : BaseSiteAdapter
    {
        public override string Name => "PremiumHotel";
        private readonly ILogger<CustomPremiumHotelAdapter> _logger;

        public CustomPremiumHotelAdapter(ILogger<CustomPremiumHotelAdapter> logger)
        {
            _logger = logger;
        }

        public override async Task<HotelSearchResult> CrawlAsync(CrawlRequest request)
        {
            var result = new HotelSearchResult
            {
                SourceSite = "PremiumHotel",
                Status = CrawlStatus.Success
            };

            // Example: Add premium-specific logic here
            result.Rooms.Add(new Room
            {
                RoomType = "Presidential Suite",
                Price = 1500,
                Currency = "USD",
                Description = "Luxury accommodations with premium services"
            });

            _logger.LogInformation("Premium hotel crawl completed");
            return result;
        }
    }
}

/// <summary>
/// Entry point for running examples.
/// </summary>
public class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Hotel Pricing Web Crawler - Examples\n");

        try
        {
            // Uncomment the example you want to run:

            // await CrawlerExamples.Example1_BasicCrawl();
            await CrawlerExamples.Example2_AutoDetectCrawl();
            // await CrawlerExamples.Example3_BatchCrawl();
            // await CrawlerExamples.Example4_CustomAdapter();
            // await CrawlerExamples.Example5_JavaScriptRendering();
            // await CrawlerExamples.Example6_ErrorHandling();
            // await CrawlerExamples.Example7_DataAnalysis();

            // Console.WriteLine("Select an example to run by uncommenting it in Program.cs");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }

        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}
