namespace LeadTracker.Api.Config;

public class AppConfig
{
    public string ApiToken { get; init; } = string.Empty;
    public string GoogleSheetId { get; init; } = string.Empty;
    public string GoogleCredsPath { get; init; } = string.Empty;

    public static AppConfig Load()
    {
        return new AppConfig
        {
            ApiToken = Environment.GetEnvironmentVariable("API_TOKEN")
                ?? throw new InvalidOperationException("API_TOKEN environment variable is required"),
            GoogleSheetId = Environment.GetEnvironmentVariable("GOOGLE_SHEET_ID")
                ?? throw new InvalidOperationException("GOOGLE_SHEET_ID environment variable is required"),
            GoogleCredsPath = Environment.GetEnvironmentVariable("GOOGLE_CREDS_PATH")
                ?? throw new InvalidOperationException("GOOGLE_CREDS_PATH environment variable is required")
        };
    }
}
