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

    private static readonly List<string> AvailableQuarters = new()
        {
            "2023-Q4", "2023-Q3", "2023-Q2", "2023-Q1",
            "2022-Q4", "2022-Q3", "2022-Q2", "2022-Q1",
            "2021-Q4", "2021-Q3", "2021-Q2", "2021-Q1",
            "2020-Q4", "2020-Q3", "2020-Q2", "2020-Q1"
        };

    public EmploymentController(StateService stateService, CensusApiService censusApiService)
    {
      _stateService = stateService;
      _censusApiService = censusApiService;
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
    /// Returns list of all available quarters in descending order (most recent first)
    /// Used for populating the quarter dropdown in the frontend
    /// </summary>
    [HttpGet("quarters")]
    public ActionResult<List<string>> GetQuarters()
    {
      // Return the hardcoded list of available quarters
      return Ok(AvailableQuarters);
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
          // Default to the most recent quarter if not provided
          request ??= new EmploymentRequest();
          request.Quarter = "2023-Q4";
        }

        // Validate that the quarter is in the available list
        if (!AvailableQuarters.Contains(request.Quarter))
        {
          return BadRequest(new { error = "Invalid quarter. Must be between 2020-Q1 and 2023-Q4" });
        }

        // Fetch employment data from Census API
        var employmentData = await _censusApiService.GetEmploymentDataAsync(
            request.StateCodes,
            request.Quarter,
            request.IncludeSexBreakdown);

        // Return the employment data sorted by state name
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
    public ActionResult<string> GetDefaultQuarter()
    {
      // Return the first quarter in the list (most recent)
      return Ok(AvailableQuarters.First());
    }
  }
}