namespace EmploymentAPI.Models
{
  /// <summary>
  /// Represents the filters/parameters sent by the frontend for employment search
  /// </summary>
  public class EmploymentRequest
  {
    // If empty or null, it means "All States"
    public List<string> StateCodes { get; set; } = new();

    public string Quarter { get; set; } = string.Empty;

    // Whether to include male/female breakdown
    public bool IncludeSexBreakdown { get; set; }
  }
}
