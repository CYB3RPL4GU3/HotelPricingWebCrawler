using HtmlAgilityPack;
using HotelCrawler.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace HotelCrawler.Services;

/// <summary>
/// Handles HTML parsing and data extraction using selectors.
/// </summary>
public class HtmlParsingService
{
    private readonly ILogger<HtmlParsingService> _logger;

    public HtmlParsingService(ILogger<HtmlParsingService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Extract a single value from HTML using selector configuration.
    /// </summary>
    public string? ExtractValue(HtmlDocument doc, SelectorConfig? selector)
    {
        if (selector == null)
            return null;

        try
        {
            HtmlNodeCollection? nodes = null;

            // Try CSS selector first
            if (!string.IsNullOrEmpty(selector.CssSelector))
            {
                nodes = doc.DocumentNode.SelectNodes(ConvertCssToXPath(selector.CssSelector));
            }

            // Fall back to XPath
            if ((nodes == null || nodes.Count == 0) && !string.IsNullOrEmpty(selector.XPath))
            {
                nodes = doc.DocumentNode.SelectNodes(selector.XPath);
            }

            // Try fallback selectors if primary selector failed
            if ((nodes == null || nodes.Count == 0) && selector.FallbackSelectors?.Any() == true)
            {
                foreach (var fallback in selector.FallbackSelectors)
                {
                    var fallbackValue = ExtractValue(doc, fallback);
                    if (!string.IsNullOrEmpty(fallbackValue))
                        return fallbackValue;
                }
            }

            if (nodes == null || nodes.Count == 0)
            {
                if (!selector.IsOptional)
                    _logger.LogWarning("No nodes found for selector: {0}", selector.CssSelector ?? selector.XPath);
                return null;
            }

            var node = nodes.Count > selector.Index ? nodes[selector.Index] : nodes[0];
            var value = selector.ExtractText
                ? node.InnerText
                : node.GetAttributeValue(selector.Attribute ?? "text", null);

            if (value != null && !string.IsNullOrEmpty(selector.RegexPattern))
            {
                var match = Regex.Match(value, selector.RegexPattern);
                return match.Success ? match.Groups[match.Groups.Count > 1 ? 1 : 0].Value : null;
            }

            return value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting value from HTML");
            return null;
        }
    }

    /// <summary>
    /// Extract multiple values from HTML.
    /// </summary>
    public List<string> ExtractValues(HtmlDocument doc, SelectorConfig? selector)
    {
        var values = new List<string>();

        if (selector == null)
            return values;

        try
        {
            HtmlNodeCollection? nodes = null;

            if (!string.IsNullOrEmpty(selector.CssSelector))
            {
                nodes = doc.DocumentNode.SelectNodes(ConvertCssToXPath(selector.CssSelector));
            }

            if ((nodes == null || nodes.Count == 0) && !string.IsNullOrEmpty(selector.XPath))
            {
                nodes = doc.DocumentNode.SelectNodes(selector.XPath);
            }

            if (nodes == null || nodes.Count == 0)
                return values;

            foreach (var node in nodes)
            {
                var value = selector.ExtractText
                    ? node.InnerText
                    : node.GetAttributeValue(selector.Attribute ?? "text", null);

                if (!string.IsNullOrEmpty(value))
                {
                    if (!string.IsNullOrEmpty(selector.RegexPattern))
                    {
                        var match = Regex.Match(value, selector.RegexPattern);
                        if (match.Success)
                            values.Add(match.Groups[match.Groups.Count > 1 ? 1 : 0].Value);
                    }
                    else
                    {
                        values.Add(value);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting values from HTML");
        }

        return values;
    }

    /// <summary>
    /// Extract all room elements from HTML.
    /// </summary>
    public List<HtmlNode> ExtractRoomNodes(HtmlDocument doc, SelectorConfig? containerSelector)
    {
        var rooms = new List<HtmlNode>();

        if (containerSelector == null)
            return rooms;

        try
        {
            HtmlNodeCollection? nodes = null;

            if (!string.IsNullOrEmpty(containerSelector.CssSelector))
            {
                nodes = doc.DocumentNode.SelectNodes(ConvertCssToXPath(containerSelector.CssSelector));
            }

            if ((nodes == null || nodes.Count == 0) && !string.IsNullOrEmpty(containerSelector.XPath))
            {
                nodes = doc.DocumentNode.SelectNodes(containerSelector.XPath);
            }

            if (nodes != null)
                rooms.AddRange(nodes);

            _logger.LogInformation("Found {0} room elements", rooms.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting room nodes");
        }

        return rooms;
    }

    /// <summary>
    /// Extract field value from a specific HTML node using field mapping.
    /// </summary>
    public string? ExtractFieldValue(HtmlNode node, FieldMapping fieldMapping)
    {
        if (fieldMapping?.Selector == null)
            return null;

        try
        {
            HtmlNodeCollection? nodes = null;

            if (!string.IsNullOrEmpty(fieldMapping.Selector.CssSelector))
            {
                nodes = node.SelectNodes(ConvertCssToXPath(fieldMapping.Selector.CssSelector));
            }

            if ((nodes == null || nodes.Count == 0) && !string.IsNullOrEmpty(fieldMapping.Selector.XPath))
            {
                nodes = node.SelectNodes(fieldMapping.Selector.XPath);
            }

            if (nodes == null || nodes.Count == 0)
                return null;

            var selectedNode = nodes[fieldMapping.Selector.Index];
            var value = fieldMapping.Selector.ExtractText
                ? selectedNode.InnerText
                : selectedNode.GetAttributeValue(fieldMapping.Selector.Attribute ?? "text", null);

            if (value == null)
                return null;

            value = value.Trim();

            // Apply text transformations
            if (!string.IsNullOrEmpty(fieldMapping.TrimPrefix) && value.StartsWith(fieldMapping.TrimPrefix))
                value = value[fieldMapping.TrimPrefix.Length..];

            if (!string.IsNullOrEmpty(fieldMapping.TrimSuffix) && value.EndsWith(fieldMapping.TrimSuffix))
                value = value[..^fieldMapping.TrimSuffix.Length];

            if (!string.IsNullOrEmpty(fieldMapping.ReplaceCharacter))
                value = value.Replace(fieldMapping.ReplaceCharacter, fieldMapping.ReplaceWith ?? "");

            // Apply regex pattern
            if (!string.IsNullOrEmpty(fieldMapping.Selector.RegexPattern))
            {
                var match = Regex.Match(value, fieldMapping.Selector.RegexPattern);
                value = match.Success ? match.Groups[match.Groups.Count > 1 ? 1 : 0].Value : null;
            }

            return value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting field value for: {0}", fieldMapping.FieldName);
            return null;
        }
    }

    /// <summary>
    /// Convert CSS selector to XPath for HtmlAgilityPack.
    /// </summary>
    private string ConvertCssToXPath(string cssSelector)
    {
        // Simple conversion - for complex selectors, prefer XPath directly
        if (cssSelector.StartsWith("."))
            return $"//*[contains(@class, '{cssSelector[1..]}')]";
        if (cssSelector.StartsWith("#"))
            return $"//*[@id='{cssSelector[1..]}']";
        return $"//{cssSelector}";
    }

    /// <summary>
    /// Load HTML from string.
    /// </summary>
    public HtmlDocument LoadHtml(string htmlContent)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(htmlContent);
        return doc;
    }
}
