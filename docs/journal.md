# LeadTracker — Session Journal

## 1. Project Snapshot
LeadTracker is a lightweight AI-assisted CRM for independent consultants. A Custom GPT talks to a backend API which reads/writes a Google Sheet (two tabs: Leads, Connectors). Backend scaffold is built and compiles. No endpoints implemented yet.

## 2. Current Architecture / Stack
- **Backend:** C# / .NET 10, ASP.NET Core Minimal API
- **Database:** Google Sheets (service account credentials on disk)
- **Auth:** Bearer token (env var `API_TOKEN`), verified in `BearerTokenMiddleware`
- **Hosting:** Local machine + Cloudflare Tunnel (to be set up after API is complete)
- **Frontend:** Custom GPT with Actions (to be configured by user after backend is done)

## 3. What Exists Now
- `LeadTracker.slnx` + `LeadTracker.Api/` project scaffold (net10.0)
- NuGet packages installed: `Google.Apis.Sheets.v4`, `FuzzySharp`, `DotNetEnv`
- `Config/AppConfig.cs` — loads `API_TOKEN`, `GOOGLE_SHEET_ID`, `GOOGLE_CREDS_PATH` from env
- `Auth/BearerTokenMiddleware.cs` — validates Bearer token on every request
- `Program.cs` — wired up with middleware + OpenAPI + SheetsService, DedupService, NotesService DI
- `Services/SheetsService.cs` — Google Sheets client; reads/writes range `A:AG` (33 cols)
- `Services/IdGenerator.cs` — generates `L-001` / `C-001` IDs from existing tab contents
- `Services/DedupService.cs` — fuzzy dedup via FuzzySharp at 85% threshold
- `Services/NotesService.cs` — `AddNoteAsync`: writes to next empty note slot; triggers dream consolidation when all 10 are full
- `Models/NoteEntry.cs` — `record NoteEntry(string Text, string Timestamp)`
- `Models/Lead.cs`, `Models/Connector.cs` — 33-column records with 10-slot `IReadOnlyList<NoteEntry> Notes`
- `Models/AppendRequest.cs`, `Models/UpdateRequest.cs`, `Models/AddNoteRequest.cs` — request bodies
- `Endpoints/SheetEndpoints.cs` — `GET /sheet/read`, `POST /sheet/append`, `POST /sheet/update`, `POST /sheet/add-note`
- `LeadTracker.Api.Tests/` — xUnit project; 27 passing tests
- `.env` filled in (API_TOKEN, GOOGLE_SHEET_ID, GOOGLE_CREDS_PATH all set)
- Google credentials file: `leadtracker-490721-ca4f297538b2.json` (project root)
- Google Sheet already exists with Leads and Connectors tabs (user confirmed)

## 4. Active Decisions / Constraints
- Credentials JSON lives one level above `LeadTracker.Api/` (project root); `GOOGLE_CREDS_PATH=../leadtracker-490721-ca4f297538b2.json`
- No HTTPS redirect locally (removed from scaffold to avoid cert friction)
- No controllers — Minimal API endpoints only
- Dedup threshold: 85% fuzzy match via FuzzySharp
- ID format: `L-001`, `L-002` for leads; `C-001`, `C-002` for connectors
- Duplicate detected → HTTP 409 with `{ duplicate_found: true, existing: {...} }`; caller passes `force: true` to bypass
- Notes are write-only via `POST /sheet/add-note` — never through `updateRecord`
- Dream function is structured concatenation (not AI-powered); upgrade path is isolated in `NotesService.Consolidate`
- Schema is 33 columns for both tabs (`A:AG`); **user must add 19 new columns to the Google Sheet headers**

## 5. Caveats / Gotchas
- `.env` file is in `LeadTracker.Api/` (not project root); `DotNetEnv` uses `TraversePath().Load()` which walks up from cwd
- Credentials JSON is excluded from git via `.gitignore` (`*.json` except `appsettings*.json`)
- **Custom GPT auth**: The GPT action must have Auth type set to **API Key / Bearer** with the value from `API_TOKEN` in `.env`. If the auth key is missing, ChatGPT gives a vague `ClientResponseError` and the request never reaches the server (no terminal logs = auth not configured, not a server/ngrok issue).
- **Custom GPT Privacy Policy URL**: ChatGPT requires this field before actions can call external servers. Use any placeholder URL if not ready.
- **ReadAsync must return typed models**: Returning raw `Dictionary<string,string>` (sheet header names) causes a schema mismatch with the OpenAPI spec — ChatGPT gets `[{"Connector ID":...}]` instead of `{"records":[{"connectorId":...}]}` and fails to parse it. Always use `Lead.FromRow()` / `Connector.FromRow()` in `ReadAsync`.
- **Server restart required after code changes**: `dotnet run` compiles at startup; a running server won't pick up source edits until restarted.
- **start.sh leaves orphan processes**: Closing the terminal running `start.sh` does NOT kill the dotnet process — it keeps running in the background on port 5030 with stale code. Always kill it explicitly: `lsof -ti :5030 | xargs kill`. If `dotnet run` fails with "address already in use", this is why.
- **Debug order for ChatGPT action errors**: (1) curl the ngrok URL with the Bearer token directly — if 200, the API is fine; (2) check `ngrok localhost:4040/api/tunnels` to confirm tunnel is live; (3) watch terminal for incoming requests — no logs = request never hit the server = ChatGPT auth not configured; (4) use the Test button inside the GPT action editor for raw HTTP response.
- **ChatGPT sends PascalCase dictionary keys**: When the GPT builds the `data` object for `appendRecord` and `updateRecord`, it capitalizes field names (e.g. `Name` instead of `name`, `StrengthOfRelationship` instead of `strengthOfRelationship`). The backend `Dictionary<string,string>` lookup is case-sensitive by default. Fix: normalize with `new Dictionary<string,string>(req.Data, StringComparer.OrdinalIgnoreCase)` before any lookups. This is already applied in `AppendAsync` and `UpdateAsync`. Silent failure symptom for updates: HTTP 200 returned but values unchanged (fallback to existing value instead of error).

## 6. Recent Progress
- Full backend scaffold + all 4 endpoints + dedup + notes + tests implemented
- Fixed `ReadAsync` to return typed `Lead`/`Connector` objects via `FromRow()` instead of raw sheet-header dicts
- Debugged ChatGPT `ClientResponseError`: root cause was missing Bearer token in GPT action auth config
- Fixed PascalCase dictionary key mismatch: `AppendAsync` and `UpdateAsync` now use `StringComparer.OrdinalIgnoreCase` when reading `req.Data`
- All 4 GPT actions confirmed working end-to-end (readSheet, appendRecord, updateRecord, addNote)
- addNote 404s were caused by a stale start.sh process running old code; fixed by killing the orphan and restarting with `dotnet run`

## 7. Next Recommended Step
Remove the temporary debug logging from `SheetsService.FindRowIndexByIdAsync`, then harden the GPT system prompt for real usage.

## 8. Resume Commands
```bash
cd /Users/cindyquendangen/Documents/LeadTracker
dotnet build
dotnet run --project LeadTracker.Api
```
