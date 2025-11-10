using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace HotelCrawler.Configuration;

/// <summary>
/// Manages loading and retrieving site configurations.
/// </summary>
public class ConfigurationManager
{
    private readonly ILogger<ConfigurationManager> _logger;
    private readonly string _configDirectory;
    private CrawlerConfiguration _configuration = new();

    public ConfigurationManager(string configDirectory, ILogger<ConfigurationManager> logger)
    {
        _configDirectory = configDirectory;
        _logger = logger;
    }

    /// <summary>
    /// Load all configurations from the config directory.
    /// </summary>
    public async Task LoadConfigurationsAsync()
    {
        try
        {
            if (!Directory.Exists(_configDirectory))
            {
                _logger.LogWarning("Configuration directory not found: {0}", _configDirectory);
                return;
            }

            var configFiles = Directory.GetFiles(_configDirectory, "*.json");
            _logger.LogInformation("Found {0} configuration file(s)", configFiles.Length);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                WriteIndented = true
            };

            foreach (var file in configFiles)
            {
                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var config = JsonSerializer.Deserialize<CrawlerConfiguration>(json, options);

                    if (config != null)
                    {
                        _configuration = config;
                        _logger.LogInformation("Loaded configuration from: {0}", Path.GetFileName(file));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to load configuration from: {0}", Path.GetFileName(file));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading configurations");
        }
    }

    /// <summary>
    /// Get a specific site configuration by name.
    /// </summary>
    public SiteConfiguration? GetSiteConfiguration(string siteName)
    {
        return _configuration.Sites?.FirstOrDefault(s => s.Name?.Equals(siteName, StringComparison.OrdinalIgnoreCase) == true);
    }

    /// <summary>
    /// Get site configuration by matching URL pattern.
    /// </summary>
    public SiteConfiguration? GetSiteConfigurationByUrl(string url)
    {
        return _configuration.Sites?.FirstOrDefault(s =>
            s.UrlPattern != null && System.Text.RegularExpressions.Regex.IsMatch(url, s.UrlPattern));
    }

    /// <summary>
    /// Get all site configurations.
    /// </summary>
    public List<SiteConfiguration> GetAllConfigurations()
    {
        return _configuration.Sites ?? new();
    }

    /// <summary>
    /// Get global HTTP client settings.
    /// </summary>
    public HttpClientSettings? GetHttpClientSettings()
    {
        return _configuration.HttpClientSettings;
    }

    /// <summary>
    /// Get retry policy settings.
    /// </summary>
    public RetryPolicySettings? GetRetryPolicySettings()
    {
        return _configuration.RetryPolicySettings;
    }

    /// <summary>
    /// Get cache settings.
    /// </summary>
    public CacheSettings? GetCacheSettings()
    {
        return _configuration.CacheSettings;
    }

    /// <summary>
    /// Save a new site configuration to file.
    /// </summary>
    public async Task SaveSiteConfigurationAsync(SiteConfiguration siteConfig)
    {
        try
        {
            if (!Directory.Exists(_configDirectory))
                Directory.CreateDirectory(_configDirectory);

            var filename = Path.Combine(_configDirectory, $"{siteConfig.Name}.json");
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(siteConfig, options);
            await File.WriteAllTextAsync(filename, json);
            _logger.LogInformation("Saved configuration: {0}", siteConfig.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save configuration: {0}", siteConfig.Name);
        }
    }
}
