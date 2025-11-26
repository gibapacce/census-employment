using Microsoft.AspNetCore.Mvc;
using EmploymentAPI.Models;
using EmploymentAPI.Models.Services;

namespace EmploymentAPI.Controllers
{
  /// <summary>
  /// API Controller for employment data endpoints
  /// Handles requests for employment statistics by state and quarter
  /// </summary>
  [ApiController]
  [Route("api/[controller]")]
  public class EmploymentController : ControllerBase
  {
    private readonly StateService _stateService;
    private readonly CensusApiService _censusApiService;
    private readonly QuartersDiscoveryService _quartersDiscoveryService;

    public EmploymentController(
        StateService stateService,
        CensusApiService censusApiService,
        QuartersDiscoveryService quartersDiscoveryService)
    {
      _stateService = stateService;
      _censusApiService = censusApiService;
      _quartersDiscoveryService = quartersDiscoveryService;
    }

    /// <summary>
    /// GET /api/employment/states
    /// Returns list of all available states with their FIPS codes
    /// Used for populating the state dropdown in the frontend
    /// </summary>
    [HttpGet("states")]
    public async Task<ActionResult<List<StateCode>>> GetStates()
    {
      try
      {
        var states = await _stateService.GetAllStatesAsync();
        return Ok(states);
      }
      catch (Exception ex)
      {
        return StatusCode(500, new { error = "Failed to fetch states", details = ex.Message });
      }
    }

    /// <summary>
    /// GET /api/employment/quarters
    /// Returns list of all available quarters discovered from Census API in descending order (most recent first)
    /// Cached for 24 hours to avoid excessive API calls during discovery
    /// </summary>
    [HttpGet("quarters")]
    public async Task<ActionResult<List<string>>> GetQuarters()
    {
      try
      {
        var quarters = await _quartersDiscoveryService.GetAvailableQuartersAsync();
        return Ok(quarters);
      }
      catch (Exception ex)
      {
        return StatusCode(500, new { error = "Failed to fetch quarters", details = ex.Message });
      }
    }

    /// <summary>
    /// POST /api/employment/search
    /// Fetches employment data based on the provided filters (states, quarter, sex breakdown)
    /// 
    /// Request body example:
    /// {
    ///   "stateCodes": ["01", "02"],  // If empty or null, defaults to "All States"
    ///   "quarter": "2023-Q4",
    ///   "includeSexBreakdown": false
    /// }
    /// </summary>
    [HttpPost("search")]
    public async Task<ActionResult<List<EmploymentData>>> SearchEmployment([FromBody] EmploymentRequest request)
    {
      try
      {
        // Validate that a quarter was provided
        if (string.IsNullOrWhiteSpace(request?.Quarter))
        {
          var availableQuarters = await _quartersDiscoveryService.GetAvailableQuartersAsync();
          request ??= new EmploymentRequest();
          request.Quarter = availableQuarters.FirstOrDefault() ?? "2023-Q4";
        }

        // Validate that the quarter exists in available quarters
        var validQuarters = await _quartersDiscoveryService.GetAvailableQuartersAsync();
        if (!validQuarters.Contains(request.Quarter))
        {
          return BadRequest(new { error = $"Invalid quarter '{request.Quarter}'. Available quarters: {string.Join(", ", validQuarters)}" });
        }

        // Fetch employment data from Census API
        var employmentData = await _censusApiService.GetEmploymentDataAsync(
            request.StateCodes,
            request.Quarter,
            request.IncludeSexBreakdown);

        return Ok(employmentData.OrderBy(e => e.StateName).ToList());
      }
      catch (Exception ex)
      {
        return StatusCode(500, new { error = "Failed to fetch employment data", details = ex.Message });
      }
    }

    /// <summary>
    /// GET /api/employment/default-quarter
    /// Returns the default quarter (most recent available)
    /// Used by frontend to set the initial dropdown value
    /// </summary>
    [HttpGet("default-quarter")]
    public async Task<ActionResult<string>> GetDefaultQuarter()
    {
      try
      {
        var quarters = await _quartersDiscoveryService.GetAvailableQuartersAsync();
        var defaultQuarter = quarters.FirstOrDefault() ?? "2023-Q4";
        return Ok(defaultQuarter);
      }
      catch (Exception ex)
      {
        return StatusCode(500, new { error = "Failed to fetch default quarter", details = ex.Message });
      }
    }

    /// <summary>
    /// POST /api/employment/refresh-quarters
    /// Force refresh the cached quarters list (admin use)
    /// Useful when new data becomes available in the Census API
    /// </summary>
    [HttpPost("refresh-quarters")]
    public async Task<ActionResult<List<string>>> RefreshQuarters()
    {
      try
      {
        var quarters = await _quartersDiscoveryService.RefreshQuartersAsync();
        return Ok(new { message = "Quarters refreshed", quarters });
      }
      catch (Exception ex)
      {
        return StatusCode(500, new { error = "Failed to refresh quarters", details = ex.Message });
      }
    }
  }
}