using HotelCrawler.Configuration;
using HotelCrawler.Models;

namespace HotelCrawler.Adapters;

/// <summary>
/// Interface for site-specific adapters that handle custom logic for crawling specific websites.
/// </summary>
public interface ISiteAdapter
{
    /// <summary>
    /// Name of this adapter.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Check if this adapter can handle the given site configuration.
    /// </summary>
    bool CanHandle(SiteConfiguration config);

    /// <summary>
    /// Preprocess the crawl request (e.g., build special URLs, set up sessions).
    /// </summary>
    Task<CrawlRequest> PreprocessAsync(CrawlRequest request);

    /// <summary>
    /// Crawl pricing information from the hotel website.
    /// </summary>
    Task<HotelSearchResult> CrawlAsync(CrawlRequest request);

    /// <summary>
    /// Post-process the crawl result (e.g., validation, data cleanup).
    /// </summary>
    Task<HotelSearchResult> PostprocessAsync(HotelSearchResult result);
}

/// <summary>
/// Base adapter providing common functionality.
/// </summary>
public abstract class BaseSiteAdapter : ISiteAdapter
{
    public abstract string Name { get; }

    public virtual bool CanHandle(SiteConfiguration config)
    {
        return config.AdapterType?.Equals(Name, StringComparison.OrdinalIgnoreCase) == true;
    }

    public virtual async Task<CrawlRequest> PreprocessAsync(CrawlRequest request)
    {
        await Task.CompletedTask;
        return request;
    }

    public abstract Task<HotelSearchResult> CrawlAsync(CrawlRequest request);

    public virtual async Task<HotelSearchResult> PostprocessAsync(HotelSearchResult result)
    {
        await Task.CompletedTask;
        return result;
    }
}
