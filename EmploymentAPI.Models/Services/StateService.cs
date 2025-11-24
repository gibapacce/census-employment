using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EmploymentAPI.Models.Services
{
  /// <summary>
  /// Provides access to the official list of FIPS state codes and helper methods
  /// for resolving user selections such as "All States".
  /// </summary>
  public class StateService
  {
    public const string AllStatesCode = "ALL";

    private static readonly StateCode AllStatesEntry = new StateCode
    {
      Code = AllStatesCode,
      Name = "All States",
      Abbreviation = "ALL",
      IsAggregate = true
    };

    private static readonly IReadOnlyList<StateCode> ActualStates = new List<StateCode>
        {
            new() { Code = "01", Name = "Alabama", Abbreviation = "AL" },
            new() { Code = "02", Name = "Alaska", Abbreviation = "AK" },
            new() { Code = "04", Name = "Arizona", Abbreviation = "AZ" },
            new() { Code = "05", Name = "Arkansas", Abbreviation = "AR" },
            new() { Code = "06", Name = "California", Abbreviation = "CA" },
            new() { Code = "08", Name = "Colorado", Abbreviation = "CO" },
            new() { Code = "09", Name = "Connecticut", Abbreviation = "CT" },
            new() { Code = "10", Name = "Delaware", Abbreviation = "DE" },
            new() { Code = "11", Name = "District of Columbia", Abbreviation = "DC" },
            new() { Code = "12", Name = "Florida", Abbreviation = "FL" },
            new() { Code = "13", Name = "Georgia", Abbreviation = "GA" },
            new() { Code = "15", Name = "Hawaii", Abbreviation = "HI" },
            new() { Code = "16", Name = "Idaho", Abbreviation = "ID" },
            new() { Code = "17", Name = "Illinois", Abbreviation = "IL" },
            new() { Code = "18", Name = "Indiana", Abbreviation = "IN" },
            new() { Code = "19", Name = "Iowa", Abbreviation = "IA" },
            new() { Code = "20", Name = "Kansas", Abbreviation = "KS" },
            new() { Code = "21", Name = "Kentucky", Abbreviation = "KY" },
            new() { Code = "22", Name = "Louisiana", Abbreviation = "LA" },
            new() { Code = "23", Name = "Maine", Abbreviation = "ME" },
            new() { Code = "24", Name = "Maryland", Abbreviation = "MD" },
            new() { Code = "25", Name = "Massachusetts", Abbreviation = "MA" },
            new() { Code = "26", Name = "Michigan", Abbreviation = "MI" },
            new() { Code = "27", Name = "Minnesota", Abbreviation = "MN" },
            new() { Code = "28", Name = "Mississippi", Abbreviation = "MS" },
            new() { Code = "29", Name = "Missouri", Abbreviation = "MO" },
            new() { Code = "30", Name = "Montana", Abbreviation = "MT" },
            new() { Code = "31", Name = "Nebraska", Abbreviation = "NE" },
            new() { Code = "32", Name = "Nevada", Abbreviation = "NV" },
            new() { Code = "33", Name = "New Hampshire", Abbreviation = "NH" },
            new() { Code = "34", Name = "New Jersey", Abbreviation = "NJ" },
            new() { Code = "35", Name = "New Mexico", Abbreviation = "NM" },
            new() { Code = "36", Name = "New York", Abbreviation = "NY" },
            new() { Code = "37", Name = "North Carolina", Abbreviation = "NC" },
            new() { Code = "38", Name = "North Dakota", Abbreviation = "ND" },
            new() { Code = "39", Name = "Ohio", Abbreviation = "OH" },
            new() { Code = "40", Name = "Oklahoma", Abbreviation = "OK" },
            new() { Code = "41", Name = "Oregon", Abbreviation = "OR" },
            new() { Code = "42", Name = "Pennsylvania", Abbreviation = "PA" },
            new() { Code = "44", Name = "Rhode Island", Abbreviation = "RI" },
            new() { Code = "45", Name = "South Carolina", Abbreviation = "SC" },
            new() { Code = "46", Name = "South Dakota", Abbreviation = "SD" },
            new() { Code = "47", Name = "Tennessee", Abbreviation = "TN" },
            new() { Code = "48", Name = "Texas", Abbreviation = "TX" },
            new() { Code = "49", Name = "Utah", Abbreviation = "UT" },
            new() { Code = "50", Name = "Vermont", Abbreviation = "VT" },
            new() { Code = "51", Name = "Virginia", Abbreviation = "VA" },
            new() { Code = "53", Name = "Washington", Abbreviation = "WA" },
            new() { Code = "54", Name = "West Virginia", Abbreviation = "WV" },
            new() { Code = "55", Name = "Wisconsin", Abbreviation = "WI" },
            new() { Code = "56", Name = "Wyoming", Abbreviation = "WY" }
        }
        .OrderBy(state => state.Name)
        .ToList();

    private static readonly IReadOnlyList<StateCode> StatesWithAggregate =
        new[] { AllStatesEntry }.Concat(ActualStates).ToList();

    private static readonly IReadOnlyDictionary<string, StateCode> StateLookup =
        ActualStates.ToDictionary(state => state.Code);

    private static readonly IReadOnlyList<string> ActualStateCodes =
        ActualStates.Select(state => state.Code).ToList();

    public Task<List<StateCode>> GetAllStatesAsync()
    {
      // Return a copy to avoid callers mutating internal collections
      return Task.FromResult(StatesWithAggregate.Select(state => new StateCode
      {
        Code = state.Code,
        Name = state.Name,
        Abbreviation = state.Abbreviation,
        IsAggregate = state.IsAggregate
      }).ToList());
    }

    public Task<StateCode?> GetStateByCodeAsync(string code)
    {
      if (string.IsNullOrWhiteSpace(code))
      {
        return Task.FromResult<StateCode?>(null);
      }

      if (string.Equals(code, AllStatesCode, System.StringComparison.OrdinalIgnoreCase))
      {
        return Task.FromResult<StateCode?>(AllStatesEntry);
      }

      return Task.FromResult(StateLookup.TryGetValue(code, out var state) ? state : null);
    }

    public async Task<string> GetStateNameByCodeAsync(string code)
    {
      var state = await GetStateByCodeAsync(code);
      return state?.Name ?? code;
    }

    /// <summary>
    /// Converts user selections into the actual list of FIPS codes to query.
    /// Empty or "ALL" selections default to every available state.
    /// </summary>
    public Task<List<string>> ResolveStateCodesAsync(IEnumerable<string>? requestedCodes)
    {
      if (requestedCodes == null)
      {
        return Task.FromResult(ActualStateCodes.ToList());
      }

      var normalized = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

      foreach (var code in requestedCodes)
      {
        if (string.IsNullOrWhiteSpace(code))
        {
          continue;
        }

        var trimmed = code.Trim();

        if (string.Equals(trimmed, AllStatesCode, System.StringComparison.OrdinalIgnoreCase))
        {
          return Task.FromResult(ActualStateCodes.ToList());
        }

        if (StateLookup.ContainsKey(trimmed))
        {
          normalized.Add(trimmed);
        }
      }

      // Fallback to "all" if nothing valid was provided
      return Task.FromResult(normalized.Count > 0 ? normalized.Select(code => StateLookup[code].Code).ToList()
                                                  : ActualStateCodes.ToList());
    }
  }
}