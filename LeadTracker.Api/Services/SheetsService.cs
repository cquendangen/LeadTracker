using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using LeadTracker.Api.Config;

namespace LeadTracker.Api.Services;

public class SheetsService
{
    private readonly Google.Apis.Sheets.v4.SheetsService _client;
    private readonly string _spreadsheetId;
    private readonly ILogger<SheetsService> _logger;

    public SheetsService(AppConfig config, ILogger<SheetsService> logger)
    {
        _logger = logger;
        using var stream = File.OpenRead(config.GoogleCredsPath);
        var credential = GoogleCredential
            .FromStream(stream)
            .CreateScoped(Google.Apis.Sheets.v4.SheetsService.Scope.Spreadsheets);

        _client = new Google.Apis.Sheets.v4.SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "LeadTracker"
        });

        _spreadsheetId = config.GoogleSheetId;
    }

    /// <summary>
    /// Returns all rows (including header) from the given tab.
    /// Row 0 is the header; data rows start at index 1.
    /// </summary>
    public async Task<IList<IList<object>>> ReadTabAsync(string tabName)
    {
        var range = $"{tabName}!A:AG";
        var request = _client.Spreadsheets.Values.Get(_spreadsheetId, range);
        var response = await request.ExecuteAsync();
        return response.Values ?? [];
    }

    /// <summary>
    /// Appends a new row to the given tab.
    /// </summary>
    public async Task AppendRowAsync(string tabName, IList<object> row)
    {
        var range = $"{tabName}!A:A";
        var body = new ValueRange { Values = [row] };

        var request = _client.Spreadsheets.Values.Append(body, _spreadsheetId, range);
        request.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;
        request.InsertDataOption = SpreadsheetsResource.ValuesResource.AppendRequest.InsertDataOptionEnum.INSERTROWS;

        await request.ExecuteAsync();
    }

    /// <summary>
    /// Updates a single row by its 1-based row index in the sheet.
    /// rowIndex 1 = header row; data rows start at 2.
    /// </summary>
    public async Task UpdateRowAsync(string tabName, int rowIndex, IList<object> row)
    {
        var range = $"{tabName}!A{rowIndex}:AG{rowIndex}";
        var body = new ValueRange { Values = [row] };

        var request = _client.Spreadsheets.Values.Update(body, _spreadsheetId, range);
        request.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;

        await request.ExecuteAsync();
    }

    /// <summary>
    /// Returns the 1-based sheet row index for the row whose column A matches the given id.
    /// Returns -1 if not found.
    /// Header is row 1; first data row is row 2.
    /// </summary>
    public async Task<int> FindRowIndexByIdAsync(string tabName, string id)
    {
        var rows = await ReadTabAsync(tabName);

        // rows[0] is header (sheet row 1); rows[i] is sheet row i+1
        for (int i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Count > 0 && row[0]?.ToString() == id)
                return i + 1; // convert to 1-based sheet index
        }

        return -1;
    }
}
