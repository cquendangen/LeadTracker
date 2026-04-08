namespace LeadTracker.Api.Models;

public record UpdateRequest
{
    public string Tab { get; init; } = string.Empty;
    public string Id { get; init; } = string.Empty;
    public Dictionary<string, string> Data { get; init; } = [];
}
