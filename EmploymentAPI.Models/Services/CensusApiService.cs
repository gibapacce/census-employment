using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace EmploymentAPI.Models.Services
{
  /// <summary>
  /// Service to interact with the U.S. Census Bureau Quarterly Workforce Indicators (QWI) API
  /// Handles fetching and parsing employment data by state and quarter
  /// </summary>
  public class CensusApiService
  {
    // Base URL for the Census Bureau QWI API
    private const string BaseUrl = "https://api.census.gov/data/timeseries/qwi/sa";
    private static readonly SemaphoreSlim ApiThrottle = new(6);
    private static readonly MemoryCacheEntryOptions CacheOptions = new()
    {
      AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6),
      SlidingExpiration = TimeSpan.FromMinutes(30)
    };

    private readonly HttpClient _httpClient;
    private readonly StateService _stateService;
    private readonly IMemoryCache _cache;

    public CensusApiService(HttpClient httpClient, StateService stateService, IMemoryCache cache)
    {
      _httpClient = httpClient;
      _stateService = stateService;
      _cache = cache;
    }

    /// <summary>
    /// Fetch employment data from Census API for a specific state, quarter, and sex
    /// </summary>
    /// <param name="stateCode">FIPS state code (e.g., "01")</param>
    /// <param name="quarter">Quarter in format "YYYY-Q#" (e.g., "2023-Q4")</param>
    /// <param name="sex">Sex code: 0=All, 1=Male, 2=Female</param>
    private async Task<long?> FetchEmploymentFromApiAsync(string stateCode, string quarter, int sex)
    {
      try
      {
        var cacheKey = $"employment::{stateCode}::{quarter}::{sex}";
        if (_cache.TryGetValue(cacheKey, out long cachedValue))
        {
          return cachedValue;
        }

        await ApiThrottle.WaitAsync();
        try
        {
          // Build the query string with required parameters
          // get=Emp: request the employment count
          // for=state:{stateCode}: filter by state
          // time={quarter}: filter by quarter
          // sex={sex}: filter by sex category
          string queryString = $"?get=Emp&for=state:{stateCode}&time={quarter}&sex={sex}";
          string url = $"{BaseUrl}{queryString}";

          // Make the HTTP GET request
          var response = await _httpClient.GetAsync(url);
          response.EnsureSuccessStatusCode();

          // Read the response content as a string
          string content = await response.Content.ReadAsStringAsync();

          // Parse the JSON response
          // Census API returns data as: [["Emp", "state", "time"], ["123456", "01", "2023-Q4"], ...]
          using JsonDocument doc = JsonDocument.Parse(content);
          JsonElement root = doc.RootElement;

          // Check if we have at least 2 rows (header + data)
          if (root.GetArrayLength() >= 2)
          {
            // Get the second row (first data row, index 1)
            JsonElement dataRow = root[1];

            // Extract the employment value (first column)
            if (dataRow.GetArrayLength() > 0)
            {
              string? empValue = dataRow[0].GetString();
              // Try to parse as long; return null if parsing fails
              if (!string.IsNullOrWhiteSpace(empValue) && long.TryParse(empValue, out long emp))
              {
                _cache.Set(cacheKey, emp, CacheOptions);
                return emp;
              }
            }
          }

          return null;
        }
        finally
        {
          ApiThrottle.Release();
        }
      }
      catch (Exception ex)
      {
        // Log or handle the error - for now, silently return null
        Console.WriteLine($"Error fetching data for state {stateCode}, quarter {quarter}: {ex.Message}");
        return null;
      }
    }

    /// <summary>
    /// Get employment data for multiple states and a specific quarter
    /// Optionally includes breakdown by sex (male/female)
    /// </summary>
    public async Task<List<EmploymentData>> GetEmploymentDataAsync(
        List<string>? stateCodes,
        string quarter,
        bool includeSexBreakdown)
    {
      var resolvedStateCodes = await _stateService.ResolveStateCodesAsync(stateCodes);

      var fetchTasks = resolvedStateCodes
          .Distinct()
          .Select(code => BuildEmploymentDataAsync(code, quarter, includeSexBreakdown));

      var results = await Task.WhenAll(fetchTasks);

      return results
          .Where(result => result != null)
          .Select(result => result!)
          .OrderBy(result => result.StateName)
          .ToList();
    }

    private async Task<EmploymentData?> BuildEmploymentDataAsync(string stateCode, string quarter, bool includeSexBreakdown)
    {
      long? totalEmployment = await FetchEmploymentFromApiAsync(stateCode, quarter, 0);

      if (!totalEmployment.HasValue)
      {
        return null;
      }

      var employmentData = new EmploymentData
      {
        StateCode = stateCode,
        StateName = await _stateService.GetStateNameByCodeAsync(stateCode),
        Quarter = quarter,
        Total = totalEmployment.Value
      };

      if (includeSexBreakdown)
      {
        var maleTask = FetchEmploymentFromApiAsync(stateCode, quarter, 1);
        var femaleTask = FetchEmploymentFromApiAsync(stateCode, quarter, 2);

        await Task.WhenAll(maleTask, femaleTask);

        employmentData.Male = maleTask.Result;
        employmentData.Female = femaleTask.Result;
      }

      return employmentData;
    }
  }
}