namespace LeadTracker.Api.Models;

public record AddNoteRequest
{
    public string Tab { get; init; } = string.Empty;
    public string Id { get; init; } = string.Empty;
    public string Note { get; init; } = string.Empty;
}
