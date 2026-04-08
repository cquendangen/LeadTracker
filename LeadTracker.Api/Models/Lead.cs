namespace LeadTracker.Api.Models;

public record Lead
{
    public string LeadId { get; init; } = string.Empty;
    public string CompanyName { get; init; } = string.Empty;
    public string ContactName { get; init; } = string.Empty;
    public string ContactRole { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string SourceType { get; init; } = string.Empty;
    public string SourceConnectorId { get; init; } = string.Empty;
    public string SourceName { get; init; } = string.Empty;

    // 10 note slots — columns 8-27 (Note1Text, Note1Timestamp, Note2Text, Note2Timestamp, ...)
    public IReadOnlyList<NoteEntry> Notes { get; init; } = EmptyNotes();

    public string NextStep { get; init; } = string.Empty;
    public string FollowUpDate { get; init; } = string.Empty;
    public string EstimatedOpportunitySize { get; init; } = string.Empty;
    public string DateCreated { get; init; } = string.Empty;
    public string LastUpdated { get; init; } = string.Empty;

    public static IReadOnlyList<NoteEntry> EmptyNotes() =>
        Enumerable.Repeat(new NoteEntry("", ""), 10).ToList().AsReadOnly();

    public static Lead FromRow(IList<object> row)
    {
        string Get(int i) => row.Count > i ? row[i]?.ToString() ?? string.Empty : string.Empty;

        var notes = new List<NoteEntry>();
        for (int i = 0; i < 10; i++)
            notes.Add(new NoteEntry(Get(8 + i * 2), Get(9 + i * 2)));

        return new Lead
        {
            LeadId                   = Get(0),
            CompanyName              = Get(1),
            ContactName              = Get(2),
            ContactRole              = Get(3),
            Status                   = Get(4),
            SourceType               = Get(5),
            SourceConnectorId        = Get(6),
            SourceName               = Get(7),
            Notes                    = notes.AsReadOnly(),
            NextStep                 = Get(28),
            FollowUpDate             = Get(29),
            EstimatedOpportunitySize = Get(30),
            DateCreated              = Get(31),
            LastUpdated              = Get(32)
        };
    }

    public IList<object> ToRow()
    {
        var row = new List<object>
        {
            LeadId, CompanyName, ContactName, ContactRole, Status,
            SourceType, SourceConnectorId, SourceName
        };

        var slots = Notes.Count == 10 ? Notes : PadNotes(Notes);
        foreach (var note in slots)
        {
            row.Add(note.Text);
            row.Add(note.Timestamp);
        }

        row.Add(NextStep);
        row.Add(FollowUpDate);
        row.Add(EstimatedOpportunitySize);
        row.Add(DateCreated);
        row.Add(LastUpdated);
        return row;
    }

    private static IEnumerable<NoteEntry> PadNotes(IReadOnlyList<NoteEntry> notes)
    {
        for (int i = 0; i < 10; i++)
            yield return i < notes.Count ? notes[i] : new NoteEntry("", "");
    }
}
