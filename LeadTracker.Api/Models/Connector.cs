namespace LeadTracker.Api.Models;

public record Connector
{
    public string ConnectorId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Company { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string RelationshipType { get; init; } = string.Empty;
    public string StrengthOfRelationship { get; init; } = string.Empty;
    public string RelevantNetwork { get; init; } = string.Empty;
    public string Industries { get; init; } = string.Empty;
    public string Geography { get; init; } = string.Empty;
    public string LastContactDate { get; init; } = string.Empty;
    public string NextFollowUpDate { get; init; } = string.Empty;

    // 10 note slots — columns 11-30 (Note1Text, Note1Timestamp, Note2Text, Note2Timestamp, ...)
    public IReadOnlyList<NoteEntry> Notes { get; init; } = Lead.EmptyNotes();

    public string DateCreated { get; init; } = string.Empty;
    public string LastUpdated { get; init; } = string.Empty;

    public static Connector FromRow(IList<object> row)
    {
        string Get(int i) => row.Count > i ? row[i]?.ToString() ?? string.Empty : string.Empty;

        var notes = new List<NoteEntry>();
        for (int i = 0; i < 10; i++)
            notes.Add(new NoteEntry(Get(11 + i * 2), Get(12 + i * 2)));

        return new Connector
        {
            ConnectorId            = Get(0),
            Name                   = Get(1),
            Company                = Get(2),
            Title                  = Get(3),
            RelationshipType       = Get(4),
            StrengthOfRelationship = Get(5),
            RelevantNetwork        = Get(6),
            Industries             = Get(7),
            Geography              = Get(8),
            LastContactDate        = Get(9),
            NextFollowUpDate       = Get(10),
            Notes                  = notes.AsReadOnly(),
            DateCreated            = Get(31),
            LastUpdated            = Get(32)
        };
    }

    public IList<object> ToRow()
    {
        var row = new List<object>
        {
            ConnectorId, Name, Company, Title, RelationshipType,
            StrengthOfRelationship, RelevantNetwork, Industries, Geography,
            LastContactDate, NextFollowUpDate
        };

        var slots = Notes.Count == 10 ? Notes : PadNotes(Notes);
        foreach (var note in slots)
        {
            row.Add(note.Text);
            row.Add(note.Timestamp);
        }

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
