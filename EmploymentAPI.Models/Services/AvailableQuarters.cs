using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace EmploymentAPI.Models.Services
{
  /// <summary>
  /// Service to dynamically discover available quarters from the Census Bureau API
  /// Rather than hardcoding quarters, this queries the API to find what data is actually available
  /// </summary>
  public class QuartersDiscoveryService
  {
    private const string BaseUrl = "https://api.census.gov/data/timeseries/qwi/sa";
    private const string CacheKey = "available_quarters";
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly MemoryCacheEntryOptions _cacheOptions = new()
    {
      AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24),
      SlidingExpiration = TimeSpan.FromHours(6)
    };

    public QuartersDiscoveryService(HttpClient httpClient, IMemoryCache cache)
    {
      _httpClient = httpClient;
      _cache = cache;
    }

    /// <summary>
    /// Get available quarters by testing a sample state (e.g., Alabama = "01")
    /// This discovers what quarters have actual data in the Census Bureau API
    /// </summary>
    public async Task<List<string>> GetAvailableQuartersAsync()
    {
      // Check cache first
      if (_cache.TryGetValue(CacheKey, out List<string>? cachedQuarters))
      {
        return cachedQuarters ?? new List<string>();
      }

      var quarters = await DiscoverQuartersAsync();
      _cache.Set(CacheKey, quarters, _cacheOptions);
      return quarters;
    }

    private async Task<List<string>> DiscoverQuartersAsync()
    {
      try
      {
        // Start from current year and go back several years
        var discoveredQuarters = new List<string>();
        int currentYear = DateTime.Now.Year;
        int startYear = currentYear - 5; // Look back 5 years

        // Test each quarter going backwards
        for (int year = currentYear; year >= startYear; year--)
        {
          for (int quarter = 4; quarter >= 1; quarter--)
          {
            string quarterStr = $"{year}-Q{quarter}";
            if (await QuarterHasDataAsync(quarterStr, "01")) // Use Alabama as test state
            {
              discoveredQuarters.Add(quarterStr);
            }
          }
        }

        // If no quarters found, return empty list (API might be down)
        if (discoveredQuarters.Count == 0)
        {
          Console.WriteLine("Warning: No quarters discovered from Census API");
        }

        return discoveredQuarters.OrderByDescending(q => q).ToList();
      }
      catch (Exception ex)
      {
        Console.WriteLine($"Error discovering quarters: {ex.Message}");
        return new List<string>();
      }
    }

    /// <summary>
    /// Test if a specific quarter has data by trying to fetch employment data
    /// </summary>
    private async Task<bool> QuarterHasDataAsync(string quarter, string stateCode)
    {
      try
      {
        string url = $"{BaseUrl}?get=Emp&for=state:{stateCode}&time={quarter}&sex=0";
        var response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
          return false;
        }

        string content = await response.Content.ReadAsStringAsync();

        using JsonDocument doc = JsonDocument.Parse(content);
        JsonElement root = doc.RootElement;

        // Check if we have data (at least header + 1 data row)
        return root.GetArrayLength() >= 2;
      }
      catch
      {
        return false;
      }
    }

    /// <summary>
    /// Force refresh the quarters cache (useful for manual updates)
    /// </summary>
    public async Task<List<string>> RefreshQuartersAsync()
    {
      _cache.Remove(CacheKey);
      return await GetAvailableQuartersAsync();
    }
  }
}