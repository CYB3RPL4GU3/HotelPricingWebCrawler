using Microsoft.Extensions.Logging;

namespace HotelCrawler.Services;

/// <summary>
/// Provides HTTP client functionality with retry logic and error handling.
/// </summary>
public class HttpClientService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HttpClientService> _logger;
    private readonly string[] _userAgents = new[]
    {
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36",
        "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36",
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:89.0) Gecko/20100101 Firefox/89.0",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/14.1.1 Safari/605.1.15"
    };

    public HttpClientService(ILogger<HttpClientService> logger, int timeoutSeconds = 30)
    {
        _logger = logger;
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            UseCookies = true,
            CookieContainer = new System.Net.CookieContainer()
        };

        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(timeoutSeconds)
        };

        SetDefaultHeaders();
    }

    private void SetDefaultHeaders()
    {
        _httpClient.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        _httpClient.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate");
        _httpClient.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");
        _httpClient.DefaultRequestHeaders.Add("Cache-Control", "no-cache");
        _httpClient.DefaultRequestHeaders.Add("Pragma", "no-cache");
    }

    /// <summary>
    /// Get a random user agent string.
    /// </summary>
    private string GetRandomUserAgent()
    {
        var random = new Random();
        return _userAgents[random.Next(_userAgents.Length)];
    }

    /// <summary>
    /// Fetch HTML content from a URL with retry logic.
    /// </summary>
    public async Task<(bool Success, string Content, string? ErrorMessage)> FetchHtmlAsync(
        string url,
        Dictionary<string, string>? customHeaders = null,
        string? userAgent = null,
        int maxRetries = 3)
    {
        var retryCount = 0;
        var delay = 1000; // Start with 1 second

        while (retryCount < maxRetries)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);

                // Set user agent
                var ua = userAgent ?? GetRandomUserAgent();
                request.Headers.Add("User-Agent", ua);

                // Add custom headers
                if (customHeaders != null)
                {
                    foreach (var header in customHeaders)
                    {
                        if (!request.Headers.Contains(header.Key))
                        {
                            request.Headers.Add(header.Key, header.Value);
                        }
                    }
                }

                _logger.LogInformation("Fetching: {0} (Attempt {1}/{2})", url, retryCount + 1, maxRetries);

                using var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    _logger.LogInformation("Successfully fetched: {0}", url);
                    return (true, content, null);
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests ||
                         response.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
                {
                    _logger.LogWarning("Rate limited or service unavailable. Waiting before retry...");
                    await Task.Delay(Math.Min(delay * 2, 30000)); // Exponential backoff
                    delay *= 2;
                    retryCount++;
                }
                else
                {
                    return (false, "", $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}");
                }
            }
            catch (TaskCanceledException)
            {
                _logger.LogWarning("Request timeout for: {0}", url);
                retryCount++;
                if (retryCount < maxRetries)
                {
                    await Task.Delay(delay);
                    delay = Math.Min(delay * 2, 30000);
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning("HTTP request error: {0}", ex.Message);
                retryCount++;
                if (retryCount < maxRetries)
                {
                    await Task.Delay(delay);
                    delay = Math.Min(delay * 2, 30000);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching {0}", url);
                return (false, "", ex.Message);
            }
        }

        return (false, "", "Max retries exceeded");
    }

    /// <summary>
    /// Post data and get response with retry logic.
    /// </summary>
    public async Task<(bool Success, string Content, string? ErrorMessage)> PostAsync(
        string url,
        HttpContent content,
        Dictionary<string, string>? customHeaders = null,
        int maxRetries = 3)
    {
        var retryCount = 0;
        var delay = 1000;

        while (retryCount < maxRetries)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
                request.Headers.Add("User-Agent", GetRandomUserAgent());

                if (customHeaders != null)
                {
                    foreach (var header in customHeaders)
                    {
                        if (!request.Headers.Contains(header.Key))
                        {
                            request.Headers.Add(header.Key, header.Value);
                        }
                    }
                }

                using var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    return (true, responseContent, null);
                }
                else
                {
                    retryCount++;
                    if (retryCount < maxRetries)
                    {
                        await Task.Delay(delay);
                        delay = Math.Min(delay * 2, 30000);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error posting to {0}", url);
                retryCount++;
                if (retryCount < maxRetries)
                {
                    await Task.Delay(delay);
                    delay = Math.Min(delay * 2, 30000);
                }
            }
        }

        return (false, "", "Failed after max retries");
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
