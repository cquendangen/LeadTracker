using LeadTracker.Api.Models;
using LeadTracker.Api.Services;

namespace LeadTracker.Api.Endpoints;

public static class SheetEndpoints
{
    private const string LeadsTab = "Leads";
    private const string ConnectorsTab = "Connectors";

    public static void MapSheetEndpoints(this WebApplication app)
    {
        app.MapGet("/sheet/read", ReadAsync);
        app.MapPost("/sheet/append", AppendAsync);
        app.MapPost("/sheet/update", UpdateAsync);
        app.MapPost("/sheet/add-note", AddNoteAsync);
    }

    // GET /sheet/read?tab=Leads[&status=warm]
    private static async Task<IResult> ReadAsync(
        string tab,
        string? status,
        SheetsService sheets)
    {
        if (!IsValidTab(tab))
            return Results.BadRequest(new { error = $"tab must be '{LeadsTab}' or '{ConnectorsTab}'" });

        var rows = await sheets.ReadTabAsync(tab);
        if (rows.Count < 2)
            return Results.Ok(new { records = Array.Empty<object>() });

        var dataRows = rows.Skip(1).ToList();

        if (tab == LeadsTab)
        {
            var leads = dataRows.Select(Lead.FromRow).ToList();
            if (!string.IsNullOrWhiteSpace(status))
                leads = leads.Where(l => l.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
            return Results.Ok(new { records = leads });
        }
        else
        {
            var connectors = dataRows.Select(Connector.FromRow).ToList();
            return Results.Ok(new { records = connectors });
        }
    }

    // POST /sheet/append
    private static async Task<IResult> AppendAsync(
        AppendRequest req,
        SheetsService sheets,
        DedupService dedup)
    {
        if (!IsValidTab(req.Tab))
            return Results.BadRequest(new { error = $"tab must be '{LeadsTab}' or '{ConnectorsTab}'" });

        var rows = await sheets.ReadTabAsync(req.Tab);
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var data = new Dictionary<string, string>(req.Data, StringComparer.OrdinalIgnoreCase);

        if (req.Tab == LeadsTab)
        {
            var companyName = data.GetValueOrDefault("companyName", string.Empty);
            if (string.IsNullOrWhiteSpace(companyName))
                return Results.BadRequest(new { error = "companyName is required for Leads" });

            if (!req.Force)
            {
                var existing = dedup.FindDuplicateLead(companyName, rows);
                if (existing is not null)
                    return Results.Conflict(new { duplicate_found = true, existing });
            }

            var id = IdGenerator.NextLeadId(rows);
            var initialNote = data.GetValueOrDefault("note", string.Empty);
            var notes = Lead.EmptyNotes().ToList();
            if (!string.IsNullOrWhiteSpace(initialNote))
                notes[0] = new NoteEntry(initialNote, now);

            var lead = new Lead
            {
                LeadId                   = id,
                CompanyName              = companyName,
                ContactName              = data.GetValueOrDefault("contactName", string.Empty),
                ContactRole              = data.GetValueOrDefault("contactRole", string.Empty),
                Status                   = data.GetValueOrDefault("status", string.Empty),
                SourceType               = data.GetValueOrDefault("sourceType", string.Empty),
                SourceConnectorId        = data.GetValueOrDefault("sourceConnectorId", string.Empty),
                SourceName               = data.GetValueOrDefault("sourceName", string.Empty),
                Notes                    = notes.AsReadOnly(),
                NextStep                 = data.GetValueOrDefault("nextStep", string.Empty),
                FollowUpDate             = data.GetValueOrDefault("followUpDate", string.Empty),
                EstimatedOpportunitySize = data.GetValueOrDefault("estimatedOpportunitySize", string.Empty),
                DateCreated              = now,
                LastUpdated              = now
            };

            await sheets.AppendRowAsync(LeadsTab, lead.ToRow());
            return Results.Created($"/sheet/read?tab=Leads", new { record = lead });
        }
        else
        {
            var name = data.GetValueOrDefault("name", string.Empty);
            if (string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "name is required for Connectors" });

            if (!req.Force)
            {
                var existing = dedup.FindDuplicateConnector(name, rows);
                if (existing is not null)
                    return Results.Conflict(new { duplicate_found = true, existing });
            }

            var id = IdGenerator.NextConnectorId(rows);
            var initialNote = data.GetValueOrDefault("note", string.Empty);
            var notes = Lead.EmptyNotes().ToList();
            if (!string.IsNullOrWhiteSpace(initialNote))
                notes[0] = new NoteEntry(initialNote, now);

            var connector = new Connector
            {
                ConnectorId            = id,
                Name                   = name,
                Company                = data.GetValueOrDefault("company", string.Empty),
                Title                  = data.GetValueOrDefault("title", string.Empty),
                RelationshipType       = data.GetValueOrDefault("relationshipType", string.Empty),
                StrengthOfRelationship = data.GetValueOrDefault("strengthOfRelationship", string.Empty),
                RelevantNetwork        = data.GetValueOrDefault("relevantNetwork", string.Empty),
                Industries             = data.GetValueOrDefault("industries", string.Empty),
                Geography              = data.GetValueOrDefault("geography", string.Empty),
                LastContactDate        = data.GetValueOrDefault("lastContactDate", string.Empty),
                NextFollowUpDate       = data.GetValueOrDefault("nextFollowUpDate", string.Empty),
                Notes                  = notes.AsReadOnly(),
                DateCreated            = now,
                LastUpdated            = now
            };

            await sheets.AppendRowAsync(ConnectorsTab, connector.ToRow());
            return Results.Created($"/sheet/read?tab=Connectors", new { record = connector });
        }
    }

    // POST /sheet/update
    private static async Task<IResult> UpdateAsync(
        UpdateRequest req,
        SheetsService sheets)
    {
        if (!IsValidTab(req.Tab))
            return Results.BadRequest(new { error = $"tab must be '{LeadsTab}' or '{ConnectorsTab}'" });

        if (string.IsNullOrWhiteSpace(req.Id))
            return Results.BadRequest(new { error = "id is required" });

        var rowIndex = await sheets.FindRowIndexByIdAsync(req.Tab, req.Id);
        if (rowIndex == -1)
            return Results.NotFound(new { error = $"{req.Id} not found in {req.Tab}" });

        var rows = await sheets.ReadTabAsync(req.Tab);
        // rowIndex is 1-based sheet index; rows list is 0-based; header at rows[0] = sheet row 1
        var existingRow = rows[rowIndex - 1];
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var data = new Dictionary<string, string>(req.Data, StringComparer.OrdinalIgnoreCase);

        if (req.Tab == LeadsTab)
        {
            var lead = Lead.FromRow(existingRow);
            var updated = lead with
            {
                CompanyName              = data.GetValueOrDefault("companyName", lead.CompanyName),
                ContactName              = data.GetValueOrDefault("contactName", lead.ContactName),
                ContactRole              = data.GetValueOrDefault("contactRole", lead.ContactRole),
                Status                   = data.GetValueOrDefault("status", lead.Status),
                SourceType               = data.GetValueOrDefault("sourceType", lead.SourceType),
                SourceConnectorId        = data.GetValueOrDefault("sourceConnectorId", lead.SourceConnectorId),
                SourceName               = data.GetValueOrDefault("sourceName", lead.SourceName),
                NextStep                 = data.GetValueOrDefault("nextStep", lead.NextStep),
                FollowUpDate             = data.GetValueOrDefault("followUpDate", lead.FollowUpDate),
                EstimatedOpportunitySize = data.GetValueOrDefault("estimatedOpportunitySize", lead.EstimatedOpportunitySize),
                LastUpdated              = now
            };

            await sheets.UpdateRowAsync(LeadsTab, rowIndex, updated.ToRow());
            return Results.Ok(new { record = updated });
        }
        else
        {
            var connector = Connector.FromRow(existingRow);
            var updated = connector with
            {
                Name                   = data.GetValueOrDefault("name", connector.Name),
                Company                = data.GetValueOrDefault("company", connector.Company),
                Title                  = data.GetValueOrDefault("title", connector.Title),
                RelationshipType       = data.GetValueOrDefault("relationshipType", connector.RelationshipType),
                StrengthOfRelationship = data.GetValueOrDefault("strengthOfRelationship", connector.StrengthOfRelationship),
                RelevantNetwork        = data.GetValueOrDefault("relevantNetwork", connector.RelevantNetwork),
                Industries             = data.GetValueOrDefault("industries", connector.Industries),
                Geography              = data.GetValueOrDefault("geography", connector.Geography),
                LastContactDate        = data.GetValueOrDefault("lastContactDate", connector.LastContactDate),
                NextFollowUpDate       = data.GetValueOrDefault("nextFollowUpDate", connector.NextFollowUpDate),
                LastUpdated            = now
            };

            await sheets.UpdateRowAsync(ConnectorsTab, rowIndex, updated.ToRow());
            return Results.Ok(new { record = updated });
        }
    }

    // POST /sheet/add-note
    private static async Task<IResult> AddNoteAsync(
        AddNoteRequest req,
        NotesService notes)
    {
        if (!IsValidTab(req.Tab))
            return Results.BadRequest(new { error = $"tab must be '{LeadsTab}' or '{ConnectorsTab}'" });

        if (string.IsNullOrWhiteSpace(req.Id))
            return Results.BadRequest(new { error = "id is required" });

        if (string.IsNullOrWhiteSpace(req.Note))
            return Results.BadRequest(new { error = "note is required" });

        var result = await notes.AddNoteAsync(req.Tab, req.Id, req.Note);
        if (result is null)
            return Results.NotFound(new { error = $"{req.Id} not found in {req.Tab}" });

        return Results.Ok(new { dream_triggered = result.DreamTriggered, record = result.Record });
    }

    private static bool IsValidTab(string tab) =>
        tab == LeadsTab || tab == ConnectorsTab;
}
