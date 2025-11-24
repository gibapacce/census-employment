namespace EmploymentAPI.Models
{
  /// <summary>
  /// Represents a U.S. state with its FIPS code
  /// </summary>
  public class StateCode
  {
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Abbreviation { get; set; } = string.Empty;

    /// <summary>
    /// Indicates aggregate virtual entries such as "All States"
    /// </summary>
    public bool IsAggregate { get; set; }
  }
}
