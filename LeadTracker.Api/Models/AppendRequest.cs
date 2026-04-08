namespace LeadTracker.Api.Models;

public record AppendRequest
{
    public string Tab { get; init; } = string.Empty;
    public Dictionary<string, string> Data { get; init; } = [];
    public bool Force { get; init; } = false;
}
