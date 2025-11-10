using HotelCrawler.Configuration;
using Microsoft.Extensions.Logging;

namespace HotelCrawler.Utilities;

/// <summary>
/// Simple cache for site configurations to avoid reloading from disk.
/// </summary>
public static class SiteConfigurationCache
{
    private static readonly Dictionary<string, SiteConfiguration> _cache = new();
    private static ILogger? _logger;

    public static void Initialize(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Add a configuration to the cache.
    /// </summary>
    public static void CacheConfiguration(SiteConfiguration config)
    {
        if (config?.Name != null)
        {
            _cache[config.Name] = config;
            _logger?.LogInformation("Cached configuration: {0}", config.Name);
        }
    }

    /// <summary>
    /// Get a configuration from the cache.
    /// </summary>
    public static SiteConfiguration? GetConfiguration(string name)
    {
        return _cache.TryGetValue(name, out var config) ? config : null;
    }

    /// <summary>
    /// Check if a configuration exists in the cache.
    /// </summary>
    public static bool HasConfiguration(string name)
    {
        return _cache.ContainsKey(name);
    }

    /// <summary>
    /// Clear all cached configurations.
    /// </summary>
    public static void Clear()
    {
        _cache.Clear();
        _logger?.LogInformation("Configuration cache cleared");
    }

    /// <summary>
    /// Get all cached configuration names.
    /// </summary>
    public static IEnumerable<string> GetAllNames()
    {
        return _cache.Keys;
    }
}
