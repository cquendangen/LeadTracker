using System.Text;
using LeadTracker.Api.Models;

namespace LeadTracker.Api.Services;

public class NotesService(SheetsService sheets)
{
    private const string LeadsTab = "Leads";

    /// <summary>
    /// Adds a note to the next available slot for the given record.
    /// If all 10 slots are full, runs the dream consolidation first, then writes to slot 2.
    /// Returns null if the record is not found.
    /// </summary>
    public async Task<AddNoteResult?> AddNoteAsync(string tab, string id, string noteText)
    {
        var rowIndex = await sheets.FindRowIndexByIdAsync(tab, id);
        if (rowIndex == -1)
            return null;

        var rows = await sheets.ReadTabAsync(tab);
        var existingRow = rows[rowIndex - 1];
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (tab == LeadsTab)
        {
            var lead = Lead.FromRow(existingRow);
            var (notes, dreamTriggered) = ResolveSlot(lead.Notes, now);
            int slot = notes.FindIndex(n => string.IsNullOrEmpty(n.Text));
            notes[slot] = new NoteEntry(noteText, now);

            var updated = lead with { Notes = notes.AsReadOnly(), LastUpdated = now };
            await sheets.UpdateRowAsync(tab, rowIndex, updated.ToRow());
            return new AddNoteResult(updated, dreamTriggered);
        }
        else
        {
            var connector = Connector.FromRow(existingRow);
            var (notes, dreamTriggered) = ResolveSlot(connector.Notes, now);
            int slot = notes.FindIndex(n => string.IsNullOrEmpty(n.Text));
            notes[slot] = new NoteEntry(noteText, now);

            var updated = connector with { Notes = notes.AsReadOnly(), LastUpdated = now };
            await sheets.UpdateRowAsync(tab, rowIndex, updated.ToRow());
            return new AddNoteResult(updated, dreamTriggered);
        }
    }

    /// <summary>
    /// If all slots are full, consolidates them into slot 1 and clears slots 2-10.
    /// Returns the mutable note list and whether dream was triggered.
    /// </summary>
    private static (List<NoteEntry> notes, bool dreamTriggered) ResolveSlot(
        IReadOnlyList<NoteEntry> current, string now)
    {
        var notes = current.ToList();
        bool allFull = notes.All(n => !string.IsNullOrEmpty(n.Text));

        if (!allFull)
            return (notes, false);

        // Dream: consolidate all 10 notes into slot 1, clear slots 2-10
        notes[0] = Consolidate(notes, now);
        for (int i = 1; i < 10; i++)
            notes[i] = new NoteEntry("", "");

        return (notes, true);
    }

    private static NoteEntry Consolidate(IList<NoteEntry> notes, string now)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"[Consolidated {now}]");
        foreach (var note in notes.Where(n => !string.IsNullOrEmpty(n.Text)))
            sb.AppendLine($"• {note.Timestamp}: {note.Text}");
        return new NoteEntry(sb.ToString().TrimEnd(), now);
    }
}

public record AddNoteResult(object Record, bool DreamTriggered);
