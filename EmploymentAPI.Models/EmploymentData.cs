namespace EmploymentAPI.Models
{
  /// <summary>
  /// Represents employment data for a specific state and quarter
  /// </summary>
  public class EmploymentData
  {
    public string StateCode { get; set; } = string.Empty;

    public string StateName { get; set; } = string.Empty;

    public string Quarter { get; set; } = string.Empty;

    public long Total { get; set; }

    public long? Male { get; set; }

    public long? Female { get; set; }
  }
}
