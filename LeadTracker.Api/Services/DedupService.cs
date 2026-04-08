using FuzzySharp;
using LeadTracker.Api.Models;

namespace LeadTracker.Api.Services;

public class DedupService
{
    private const int Threshold = 85;

    /// <summary>
    /// Checks if a lead with a similar Company Name already exists.
    /// Returns the matching Lead if score >= threshold, otherwise null.
    /// </summary>
    public Lead? FindDuplicateLead(string companyName, IList<IList<object>> rows)
    {
        foreach (var row in rows.Skip(1)) // skip header
        {
            if (row.Count < 2) continue;
            var existing = row[1]?.ToString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(existing)) continue;

            int score = Fuzz.Ratio(
                companyName.ToLowerInvariant(),
                existing.ToLowerInvariant());

            if (score >= Threshold)
                return Lead.FromRow(row);
        }
        return null;
    }

    /// <summary>
    /// Checks if a connector with a similar Name already exists.
    /// Returns the matching Connector if score >= threshold, otherwise null.
    /// </summary>
    public Connector? FindDuplicateConnector(string name, IList<IList<object>> rows)
    {
        foreach (var row in rows.Skip(1)) // skip header
        {
            if (row.Count < 2) continue;
            var existing = row[1]?.ToString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(existing)) continue;

            int score = Fuzz.Ratio(
                name.ToLowerInvariant(),
                existing.ToLowerInvariant());

            if (score >= Threshold)
                return Connector.FromRow(row);
        }
        return null;
    }
}
