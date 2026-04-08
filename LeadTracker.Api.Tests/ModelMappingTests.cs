using LeadTracker.Api.Models;

namespace LeadTracker.Api.Tests;

public class ModelMappingTests
{
    // Builds a 33-column Lead row:
    // 0-7: id fields, 8-27: 10 note pairs, 28-32: trailing fields
    private static List<object> BuildLeadRow(string note1 = "", string note1ts = "")
    {
        var row = new List<object>
        {
            "L-001", "Acme Corp", "Jane Doe", "CEO", "Warm",
            "Referral", "C-001", "Bob"
        };
        // 10 note slots (20 columns)
        row.Add(note1);   // Note1 text
        row.Add(note1ts); // Note1 timestamp
        for (int i = 1; i < 10; i++) { row.Add(""); row.Add(""); }
        // trailing fields
        row.Add("Send intro email"); // NextStep (col 28)
        row.Add("2026-04-15");       // FollowUpDate (col 29)
        row.Add("50000");            // EstimatedOpportunitySize (col 30)
        row.Add("2026-04-01");       // DateCreated (col 31)
        row.Add("2026-04-01");       // LastUpdated (col 32)
        return row;
    }

    // Builds a 33-column Connector row:
    // 0-10: id/contact fields, 11-30: 10 note pairs, 31-32: date fields
    private static List<object> BuildConnectorRow(string note1 = "", string note1ts = "")
    {
        var row = new List<object>
        {
            "C-001", "Bob Miller", "Acme", "Advisor", "Friend",
            "Strong", "Small biz owners", "Retail, Food", "Chicago",
            "2026-03-01", "2026-05-01"
        };
        // 10 note slots (20 columns)
        row.Add(note1);   // Note1 text
        row.Add(note1ts); // Note1 timestamp
        for (int i = 1; i < 10; i++) { row.Add(""); row.Add(""); }
        // date fields
        row.Add("2026-04-01"); // DateCreated (col 31)
        row.Add("2026-04-01"); // LastUpdated (col 32)
        return row;
    }

    // --- Lead ---

    [Fact]
    public void Lead_FromRow_maps_all_columns()
    {
        var row = BuildLeadRow("Good prospect", "2026-04-01 10:00:00");

        var lead = Lead.FromRow(row);

        Assert.Equal("L-001", lead.LeadId);
        Assert.Equal("Acme Corp", lead.CompanyName);
        Assert.Equal("Jane Doe", lead.ContactName);
        Assert.Equal("CEO", lead.ContactRole);
        Assert.Equal("Warm", lead.Status);
        Assert.Equal("Referral", lead.SourceType);
        Assert.Equal("C-001", lead.SourceConnectorId);
        Assert.Equal("Bob", lead.SourceName);
        Assert.Equal(10, lead.Notes.Count);
        Assert.Equal("Good prospect", lead.Notes[0].Text);
        Assert.Equal("2026-04-01 10:00:00", lead.Notes[0].Timestamp);
        Assert.Equal("", lead.Notes[1].Text);
        Assert.Equal("Send intro email", lead.NextStep);
        Assert.Equal("2026-04-15", lead.FollowUpDate);
        Assert.Equal("50000", lead.EstimatedOpportunitySize);
        Assert.Equal("2026-04-01", lead.DateCreated);
        Assert.Equal("2026-04-01", lead.LastUpdated);
    }

    [Fact]
    public void Lead_FromRow_handles_short_row_with_empty_strings()
    {
        var row = new List<object> { "L-001", "Acme Corp" };
        var lead = Lead.FromRow(row);

        Assert.Equal("L-001", lead.LeadId);
        Assert.Equal("Acme Corp", lead.CompanyName);
        Assert.Equal(string.Empty, lead.Status);
        Assert.Equal(10, lead.Notes.Count);
        Assert.All(lead.Notes, n => { Assert.Equal("", n.Text); Assert.Equal("", n.Timestamp); });
        Assert.Equal(string.Empty, lead.DateCreated);
    }

    [Fact]
    public void Lead_ToRow_round_trips_correctly()
    {
        var originalRow = BuildLeadRow("Note", "2026-04-01 10:00:00");
        var lead = Lead.FromRow(originalRow);
        var row = lead.ToRow();
        var roundTripped = Lead.FromRow(row);

        Assert.Equal(lead.LeadId, roundTripped.LeadId);
        Assert.Equal(lead.CompanyName, roundTripped.CompanyName);
        Assert.Equal(lead.Status, roundTripped.Status);
        Assert.Equal(lead.NextStep, roundTripped.NextStep);
        Assert.Equal(lead.DateCreated, roundTripped.DateCreated);
        Assert.Equal(lead.Notes.Count, roundTripped.Notes.Count);
        Assert.True(lead.Notes.SequenceEqual(roundTripped.Notes));
    }

    [Fact]
    public void Lead_ToRow_produces_33_columns()
    {
        var lead = Lead.FromRow(BuildLeadRow());
        Assert.Equal(33, lead.ToRow().Count);
    }

    // --- Connector ---

    [Fact]
    public void Connector_FromRow_maps_all_columns()
    {
        var row = BuildConnectorRow("Great connector", "2026-04-01 10:00:00");

        var connector = Connector.FromRow(row);

        Assert.Equal("C-001", connector.ConnectorId);
        Assert.Equal("Bob Miller", connector.Name);
        Assert.Equal("Acme", connector.Company);
        Assert.Equal("Advisor", connector.Title);
        Assert.Equal("Friend", connector.RelationshipType);
        Assert.Equal("Strong", connector.StrengthOfRelationship);
        Assert.Equal("Small biz owners", connector.RelevantNetwork);
        Assert.Equal("Retail, Food", connector.Industries);
        Assert.Equal("Chicago", connector.Geography);
        Assert.Equal("2026-03-01", connector.LastContactDate);
        Assert.Equal("2026-05-01", connector.NextFollowUpDate);
        Assert.Equal(10, connector.Notes.Count);
        Assert.Equal("Great connector", connector.Notes[0].Text);
        Assert.Equal("2026-04-01 10:00:00", connector.Notes[0].Timestamp);
        Assert.Equal("", connector.Notes[1].Text);
        Assert.Equal("2026-04-01", connector.DateCreated);
        Assert.Equal("2026-04-01", connector.LastUpdated);
    }

    [Fact]
    public void Connector_ToRow_round_trips_correctly()
    {
        var originalRow = BuildConnectorRow("Good note", "2026-04-01 09:00:00");
        var connector = Connector.FromRow(originalRow);
        var row = connector.ToRow();
        var roundTripped = Connector.FromRow(row);

        Assert.Equal(connector.ConnectorId, roundTripped.ConnectorId);
        Assert.Equal(connector.Name, roundTripped.Name);
        Assert.Equal(connector.Geography, roundTripped.Geography);
        Assert.Equal(connector.DateCreated, roundTripped.DateCreated);
        Assert.Equal(connector.Notes.Count, roundTripped.Notes.Count);
        Assert.True(connector.Notes.SequenceEqual(roundTripped.Notes));
    }

    [Fact]
    public void Connector_ToRow_produces_33_columns()
    {
        var connector = Connector.FromRow(BuildConnectorRow());
        Assert.Equal(33, connector.ToRow().Count);
    }
}
