namespace LeadTracker.Api.Services;

public static class IdGenerator
{
    /// <summary>
    /// Generates the next Lead ID (L-001, L-002, ...) given existing rows.
    /// rows should be the full tab contents including the header row.
    /// Column A (index 0) holds the ID.
    /// </summary>
    public static string NextLeadId(IList<IList<object>> rows) => NextId("L", rows);

    /// <summary>
    /// Generates the next Connector ID (C-001, C-002, ...) given existing rows.
    /// </summary>
    public static string NextConnectorId(IList<IList<object>> rows) => NextId("C", rows);

    private static string NextId(string prefix, IList<IList<object>> rows)
    {
        int max = 0;

        // Skip header row (index 0); scan column A for existing IDs
        foreach (var row in rows.Skip(1))
        {
            if (row.Count == 0) continue;
            var cell = row[0]?.ToString() ?? string.Empty;

            // Expected format: "L-001" or "C-042"
            if (cell.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(cell[(prefix.Length + 1)..], out int num))
            {
                if (num > max) max = num;
            }
        }

        return $"{prefix}-{(max + 1):D3}";
    }
}
