using LeadTracker.Api.Services;

namespace LeadTracker.Api.Tests;

public class IdGeneratorTests
{
    // Helpers to build fake sheet rows

    private static IList<IList<object>> LeadRows(params string[] ids)
    {
        var rows = new List<IList<object>>
        {
            // header row
            new List<object> { "Lead ID", "Company Name" }
        };
        foreach (var id in ids)
            rows.Add(new List<object> { id, "Some Company" });
        return rows;
    }

    private static IList<IList<object>> ConnectorRows(params string[] ids)
    {
        var rows = new List<IList<object>>
        {
            new List<object> { "Connector ID", "Name" }
        };
        foreach (var id in ids)
            rows.Add(new List<object> { id, "Some Person" });
        return rows;
    }

    // --- NextLeadId ---

    [Fact]
    public void NextLeadId_returns_L001_when_sheet_is_empty()
    {
        var rows = LeadRows();
        Assert.Equal("L-001", IdGenerator.NextLeadId(rows));
    }

    [Fact]
    public void NextLeadId_increments_past_highest_existing_id()
    {
        var rows = LeadRows("L-001", "L-002", "L-003");
        Assert.Equal("L-004", IdGenerator.NextLeadId(rows));
    }

    [Fact]
    public void NextLeadId_handles_gaps_in_sequence()
    {
        var rows = LeadRows("L-001", "L-005");
        Assert.Equal("L-006", IdGenerator.NextLeadId(rows));
    }

    [Fact]
    public void NextLeadId_ignores_connector_ids_in_lead_tab()
    {
        // Should not be confused by a stray C- prefixed value
        var rows = LeadRows("L-001", "C-002");
        Assert.Equal("L-002", IdGenerator.NextLeadId(rows));
    }

    [Fact]
    public void NextLeadId_ignores_empty_rows()
    {
        var rows = LeadRows("L-001");
        rows.Add(new List<object>()); // empty row
        Assert.Equal("L-002", IdGenerator.NextLeadId(rows));
    }

    [Fact]
    public void NextLeadId_pads_to_three_digits()
    {
        var ids = Enumerable.Range(1, 9).Select(i => $"L-{i:D3}").ToArray();
        var rows = LeadRows(ids);
        Assert.Equal("L-010", IdGenerator.NextLeadId(rows));
    }

    // --- NextConnectorId ---

    [Fact]
    public void NextConnectorId_returns_C001_when_sheet_is_empty()
    {
        var rows = ConnectorRows();
        Assert.Equal("C-001", IdGenerator.NextConnectorId(rows));
    }

    [Fact]
    public void NextConnectorId_increments_past_highest_existing_id()
    {
        var rows = ConnectorRows("C-001", "C-002");
        Assert.Equal("C-003", IdGenerator.NextConnectorId(rows));
    }

    [Fact]
    public void NextConnectorId_ignores_lead_ids_in_connector_tab()
    {
        var rows = ConnectorRows("C-001", "L-005");
        Assert.Equal("C-002", IdGenerator.NextConnectorId(rows));
    }
}
