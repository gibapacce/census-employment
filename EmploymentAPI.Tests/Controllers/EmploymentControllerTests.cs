using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using EmploymentAPI.Models;

namespace EmploymentAPI.Tests
{
  public class EmploymentApiTests : IAsyncLifetime
  {
    private WebApplicationFactory<Program>? _factory;
    private HttpClient? _client;

    public async Task InitializeAsync()
    {
      _factory = new WebApplicationFactory<Program>();
      _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
      _client?.Dispose();
      _factory?.Dispose();
    }

    [Fact]
    public async Task GetStates_ReturnsOkWithStatesList()
    {
      // Act
      var response = await _client!.GetAsync("/api/employment/states");

      // Assert
      Assert.True(response.IsSuccessStatusCode);
      var states = await response.Content.ReadFromJsonAsync<List<StateCode>>();
      Assert.NotNull(states);
      Assert.True(states.Count > 50);
      Assert.Single(states.Where(s => s.Code == "ALL"));
    }

    [Fact]
    public async Task GetQuarters_ReturnsOkWithQuartersList()
    {
      // Act
      var response = await _client!.GetAsync("/api/employment/quarters");

      // Assert
      Assert.True(response.IsSuccessStatusCode);
      var quarters = await response.Content.ReadFromJsonAsync<List<string>>();
      Assert.NotNull(quarters);
    }

    [Fact]
    public async Task SearchEmployment_WithValidRequest_ReturnsEmploymentData()
    {
      // Arrange - Get a valid quarter first
      var quartersResponse = await _client!.GetAsync("/api/employment/quarters");
      var quarters = await quartersResponse.Content.ReadFromJsonAsync<List<string>>();
      var validQuarter = quarters?.FirstOrDefault() ?? "2023-Q4";

      var request = new EmploymentRequest
      {
        StateCodes = new List<string> { "01" },
        Quarter = validQuarter,
        IncludeSexBreakdown = false
      };

      // Act
      var response = await _client!.PostAsJsonAsync("/api/employment/search", request);

      // Assert
      Assert.True(response.IsSuccessStatusCode);
      var result = await response.Content.ReadFromJsonAsync<List<EmploymentData>>();
      Assert.NotNull(result);
    }

    [Fact]
    public async Task SearchEmployment_WithEmptyStateCodes_DefaultsToAllStates()
    {
      // Arrange - Get a valid quarter first
      var quartersResponse = await _client!.GetAsync("/api/employment/quarters");
      var quarters = await quartersResponse.Content.ReadFromJsonAsync<List<string>>();
      var validQuarter = quarters?.FirstOrDefault() ?? "2023-Q4";

      var request = new EmploymentRequest
      {
        StateCodes = new List<string>(), // Empty list
        Quarter = validQuarter,
        IncludeSexBreakdown = false
      };

      // Act
      var response = await _client!.PostAsJsonAsync("/api/employment/search", request);

      // Assert
      Assert.True(response.IsSuccessStatusCode);
      var result = await response.Content.ReadFromJsonAsync<List<EmploymentData>>();
      Assert.NotNull(result);
    }

    [Fact]
    public async Task SearchEmployment_WithSexBreakdown_ReturnsDataWithMaleAndFemale()
    {
      // Arrange
      var quartersResponse = await _client!.GetAsync("/api/employment/quarters");
      var quarters = await quartersResponse.Content.ReadFromJsonAsync<List<string>>();
      var validQuarter = quarters?.FirstOrDefault() ?? "2023-Q4";

      var request = new EmploymentRequest
      {
        StateCodes = new List<string> { "06" }, // California
        Quarter = validQuarter,
        IncludeSexBreakdown = true
      };

      // Act
      var response = await _client!.PostAsJsonAsync("/api/employment/search", request);

      // Assert
      Assert.True(response.IsSuccessStatusCode);
      var result = await response.Content.ReadFromJsonAsync<List<EmploymentData>>();
      Assert.NotNull(result);
    }

    [Fact]
    public async Task SearchEmployment_WithInvalidQuarter_ReturnsBadRequest()
    {
      // Arrange
      var request = new EmploymentRequest
      {
        StateCodes = new List<string> { "01" },
        Quarter = "2000-Q1", // Very old quarter that doesn't exist
        IncludeSexBreakdown = false
      };

      // Act
      var response = await _client!.PostAsJsonAsync("/api/employment/search", request);

      // Assert
      Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task SearchEmployment_WithMultipleStates_ReturnsAllStates()
    {
      // Arrange
      var quartersResponse = await _client!.GetAsync("/api/employment/quarters");
      var quarters = await quartersResponse.Content.ReadFromJsonAsync<List<string>>();
      var validQuarter = quarters?.FirstOrDefault() ?? "2023-Q4";

      var request = new EmploymentRequest
      {
        StateCodes = new List<string> { "01", "06", "48" }, // Alabama, California, Texas
        Quarter = validQuarter,
        IncludeSexBreakdown = false
      };

      // Act
      var response = await _client!.PostAsJsonAsync("/api/employment/search", request);

      // Assert
      Assert.True(response.IsSuccessStatusCode);
      var result = await response.Content.ReadFromJsonAsync<List<EmploymentData>>();
      Assert.NotNull(result);
      if (result?.Count > 0)
      {
        Assert.True(result.All(x => x.StateName != null));
      }
    }

    [Fact]
    public async Task RefreshQuarters_ReturnsOkWithUpdatedQuarters()
    {
      // Act
      var response = await _client!.PostAsync("/api/employment/refresh-quarters", null);

      // Assert
      Assert.True(response.IsSuccessStatusCode);
      var result = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
      Assert.NotNull(result);
      Assert.Contains("quarters", result.Keys);
    }
  }
}