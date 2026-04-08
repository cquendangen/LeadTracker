using LeadTracker.Api.Services;

namespace LeadTracker.Api.Tests;

public class DedupServiceTests
{
    private readonly DedupService _dedup = new();

    private static IList<IList<object>> LeadRows(params string[] companyNames)
    {
        var rows = new List<IList<object>>
        {
            new List<object> { "Lead ID", "Company Name" }
        };
        int i = 1;
        foreach (var name in companyNames)
            rows.Add(new List<object> { $"L-{i++:D3}", name });
        return rows;
    }

    private static IList<IList<object>> ConnectorRows(params string[] names)
    {
        var rows = new List<IList<object>>
        {
            new List<object> { "Connector ID", "Name" }
        };
        int i = 1;
        foreach (var name in names)
            rows.Add(new List<object> { $"C-{i++:D3}", name });
        return rows;
    }

    // --- FindDuplicateLead ---

    [Fact]
    public void FindDuplicateLead_returns_null_when_sheet_is_empty()
    {
        var rows = LeadRows();
        Assert.Null(_dedup.FindDuplicateLead("Acme Corp", rows));
    }

    [Fact]
    public void FindDuplicateLead_returns_null_when_no_close_match()
    {
        var rows = LeadRows("Globex Industries", "Initech LLC");
        Assert.Null(_dedup.FindDuplicateLead("Acme Corp", rows));
    }

    [Fact]
    public void FindDuplicateLead_returns_match_on_exact_name()
    {
        var rows = LeadRows("Acme Corp");
        var result = _dedup.FindDuplicateLead("Acme Corp", rows);
        Assert.NotNull(result);
        Assert.Equal("Acme Corp", result.CompanyName);
    }

    [Fact]
    public void FindDuplicateLead_returns_match_on_near_duplicate()
    {
        // One character difference — clearly the same company
        var rows = LeadRows("Acme Corp");
        var result = _dedup.FindDuplicateLead("Acme Corp.", rows);
        Assert.NotNull(result);
    }

    [Fact]
    public void FindDuplicateLead_is_case_insensitive()
    {
        var rows = LeadRows("acme corp");
        var result = _dedup.FindDuplicateLead("ACME CORP", rows);
        Assert.NotNull(result);
    }

    [Fact]
    public void FindDuplicateLead_returns_null_for_partial_word_match_below_threshold()
    {
        var rows = LeadRows("Acme");
        // "Acme" vs "Acme Baker Consulting" — low ratio, should not match
        Assert.Null(_dedup.FindDuplicateLead("Acme Baker Consulting Group", rows));
    }

    // --- FindDuplicateConnector ---

    [Fact]
    public void FindDuplicateConnector_returns_null_when_sheet_is_empty()
    {
        var rows = ConnectorRows();
        Assert.Null(_dedup.FindDuplicateConnector("Jane Smith", rows));
    }

    [Fact]
    public void FindDuplicateConnector_returns_match_on_exact_name()
    {
        var rows = ConnectorRows("Jane Smith");
        var result = _dedup.FindDuplicateConnector("Jane Smith", rows);
        Assert.NotNull(result);
        Assert.Equal("Jane Smith", result.Name);
    }

    [Fact]
    public void FindDuplicateConnector_returns_match_on_near_duplicate()
    {
        var rows = ConnectorRows("Jon Smith");
        var result = _dedup.FindDuplicateConnector("John Smith", rows);
        Assert.NotNull(result);
    }

    [Fact]
    public void FindDuplicateConnector_returns_null_when_no_close_match()
    {
        var rows = ConnectorRows("Alice Johnson", "Bob Martinez");
        Assert.Null(_dedup.FindDuplicateConnector("Jane Smith", rows));
    }

    [Fact]
    public void FindDuplicateConnector_is_case_insensitive()
    {
        var rows = ConnectorRows("jane smith");
        var result = _dedup.FindDuplicateConnector("JANE SMITH", rows);
        Assert.NotNull(result);
    }
}
