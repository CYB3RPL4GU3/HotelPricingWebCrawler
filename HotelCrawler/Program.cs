using HotelCrawler.Adapters;
using HotelCrawler.Configuration;
using HotelCrawler.Core;
using HotelCrawler.Models;
using HotelCrawler.Services;
using HotelCrawler.Utilities;
using Microsoft.Extensions.DependencyInjection;

// Store crawler globally for use by controllers
CrawlerService? _crawler = null;

// Create ASP.NET Core web application builder
var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddLogging(loggingBuilder =>
{
    loggingBuilder.AddConsole();
    loggingBuilder.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Information);
});

// Add crawler services
builder.Services.AddSingleton<HttpClientService>();
builder.Services.AddSingleton<HtmlParsingService>();

// Add a factory for CrawlerService
builder.Services.AddSingleton<Func<CrawlerService>>(sp =>
{
    return () => _crawler ?? throw new InvalidOperationException("Crawler not initialized");
});

// Build the application
var app = builder.Build();

// Configure the HTTP request pipeline
app.UseHttpsRedirection();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Initialize crawler service at startup
var logger = app.Services.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Program>>();
logger.LogInformation("Hotel Pricing Web Crawler API - Starting");

// Initialize configuration cache
SiteConfigurationCache.Initialize(logger);

// Load configurations
var configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Configs");
var configLoggerFactory = app.Services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>();
var configLogger = configLoggerFactory.CreateLogger<HotelCrawler.Configuration.ConfigurationManager>();
var configManager = new HotelCrawler.Configuration.ConfigurationManager(configDir, configLogger);
await configManager.LoadConfigurationsAsync();

// Get core services and create crawler
var httpClient = app.Services.GetRequiredService<HttpClientService>();
var htmlParser = app.Services.GetRequiredService<HtmlParsingService>();
var crawlerLogger = configLoggerFactory.CreateLogger<CrawlerService>();

_crawler = new CrawlerService(configManager, httpClient, htmlParser, crawlerLogger);
var adapterLogger = configLoggerFactory.CreateLogger<GenericSiteAdapter>();
_crawler.RegisterAdapter(new GenericSiteAdapter(httpClient, htmlParser, adapterLogger));

// Add crawler to service provider for dependency injection
var crawlerServiceProvider = app.Services as IServiceProvider;
var crawlerServiceCollection = new ServiceCollection();
crawlerServiceCollection.AddSingleton(_crawler);

logger.LogInformation("Hotel Pricing Web Crawler API - Initialized on {0}", DateTime.UtcNow);

app.MapControllers();

// Run the application
await app.RunAsync();
