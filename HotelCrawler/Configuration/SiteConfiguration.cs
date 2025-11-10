namespace HotelCrawler.Configuration;

/// <summary>
/// Selector configuration for finding specific elements in HTML.
/// </summary>
public class SelectorConfig
{
    /// <summary>
    /// CSS selector to use.
    /// </summary>
    public string? CssSelector { get; set; }

    /// <summary>
    /// XPath to use as an alternative to CSS selector.
    /// </summary>
    public string? XPath { get; set; }

    /// <summary>
    /// Attribute to extract from the matched element.
    /// </summary>
    public string? Attribute { get; set; }

    /// <summary>
    /// Whether to extract inner text instead of attribute.
    /// </summary>
    public bool ExtractText { get; set; } = true;

    /// <summary>
    /// Regular expression pattern for value extraction/validation.
    /// </summary>
    public string? RegexPattern { get; set; }

    /// <summary>
    /// Index to use if multiple elements are matched (0-based).
    /// </summary>
    public int Index { get; set; } = 0;

    /// <summary>
    /// Whether this selector is optional (won't fail if not found).
    /// </summary>
    public bool IsOptional { get; set; } = false;

    /// <summary>
    /// Fallback selectors to try if primary selector fails.
    /// </summary>
    public List<SelectorConfig> FallbackSelectors { get; set; } = new();
}

/// <summary>
/// Field mapping configuration for extracting specific data fields.
/// </summary>
public class FieldMapping
{
    /// <summary>
    /// Target property name to map to (e.g., "Price", "RoomType").
    /// </summary>
    public string? FieldName { get; set; }

    /// <summary>
    /// Selector configuration for finding this field's value.
    /// </summary>
    public SelectorConfig? Selector { get; set; }

    /// <summary>
    /// Data type for parsing/conversion.
    /// </summary>
    public string? DataType { get; set; } = "string";

    /// <summary>
    /// Prefix to trim from the value.
    /// </summary>
    public string? TrimPrefix { get; set; }

    /// <summary>
    /// Suffix to trim from the value.
    /// </summary>
    public string? TrimSuffix { get; set; }

    /// <summary>
    /// Character to replace in the value.
    /// </summary>
    public string? ReplaceCharacter { get; set; }

    /// <summary>
    /// Replacement for the character.
    /// </summary>
    public string? ReplaceWith { get; set; }
}

/// <summary>
/// Configuration for a single site/hotel website.
/// </summary>
public class SiteConfiguration
{
    /// <summary>
    /// Unique identifier for this configuration.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// URL pattern this configuration applies to.
    /// </summary>
    public string? UrlPattern { get; set; }

    /// <summary>
    /// Base URL for the hotel/website.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Selector for finding individual room elements.
    /// </summary>
    public SelectorConfig? RoomContainerSelector { get; set; }

    /// <summary>
    /// Field mappings for room data extraction.
    /// </summary>
    public List<FieldMapping> RoomFieldMappings { get; set; } = new();

    /// <summary>
    /// Field mappings for hotel metadata.
    /// </summary>
    public List<FieldMapping> HotelFieldMappings { get; set; } = new();

    /// <summary>
    /// Wait time (ms) before scraping (for JS rendering).
    /// </summary>
    public int WaitTimeMs { get; set; } = 0;

    /// <summary>
    /// Whether JavaScript execution is required.
    /// </summary>
    public bool RequiresJavaScript { get; set; } = false;

    /// <summary>
    /// Custom headers to send with requests.
    /// </summary>
    public Dictionary<string, string> CustomHeaders { get; set; } = new();

    /// <summary>
    /// User-Agent to use for requests.
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Adapter type to use for this site (if custom logic needed).
    /// </summary>
    public string? AdapterType { get; set; }

    /// <summary>
    /// Additional configuration parameters.
    /// </summary>
    public Dictionary<string, object> CustomParameters { get; set; } = new();

    /// <summary>
    /// Authentication method if required.
    /// </summary>
    public string? AuthenticationMethod { get; set; }

    /// <summary>
    /// Selector for pagination (if applicable).
    /// </summary>
    public SelectorConfig? PaginationSelector { get; set; }

    /// <summary>
    /// Maximum pages to crawl.
    /// </summary>
    public int MaxPages { get; set; } = 1;
}

/// <summary>
/// Root configuration containing all site configurations.
/// </summary>
public class CrawlerConfiguration
{
    /// <summary>
    /// List of all site configurations.
    /// </summary>
    public List<SiteConfiguration> Sites { get; set; } = new();

    /// <summary>
    /// Global HTTP client settings.
    /// </summary>
    public HttpClientSettings? HttpClientSettings { get; set; }

    /// <summary>
    /// Retry policy settings.
    /// </summary>
    public RetryPolicySettings? RetryPolicySettings { get; set; }

    /// <summary>
    /// Caching settings.
    /// </summary>
    public CacheSettings? CacheSettings { get; set; }
}

/// <summary>
/// HTTP client settings.
/// </summary>
public class HttpClientSettings
{
    /// <summary>
    /// Request timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Whether to follow redirects.
    /// </summary>
    public bool FollowRedirects { get; set; } = true;

    /// <summary>
    /// Maximum number of redirects.
    /// </summary>
    public int MaxRedirects { get; set; } = 5;

    /// <summary>
    /// Default user agent string.
    /// </summary>
    public string? DefaultUserAgent { get; set; }

    /// <summary>
    /// Accept-Language header value.
    /// </summary>
    public string? AcceptLanguage { get; set; } = "en-US,en;q=0.9";
}

/// <summary>
/// Retry policy settings.
/// </summary>
public class RetryPolicySettings
{
    /// <summary>
    /// Maximum number of retry attempts.
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Initial delay between retries (milliseconds).
    /// </summary>
    public int InitialDelayMs { get; set; } = 1000;

    /// <summary>
    /// Maximum delay between retries (milliseconds).
    /// </summary>
    public int MaxDelayMs { get; set; } = 10000;

    /// <summary>
    /// Multiplier for exponential backoff.
    /// </summary>
    public double BackoffMultiplier { get; set; } = 2.0;
}

/// <summary>
/// Cache settings.
/// </summary>
public class CacheSettings
{
    /// <summary>
    /// Whether caching is enabled.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Cache duration in minutes.
    /// </summary>
    public int DurationMinutes { get; set; } = 60;

    /// <summary>
    /// Cache key prefix.
    /// </summary>
    public string? KeyPrefix { get; set; } = "hotel_crawler_";
}
