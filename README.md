# LeadTracker

LeadTracker is a lightweight AI-assisted CRM for independent consultants. A Custom GPT (ChatGPT) serves as the interface — you talk to it in plain English to manage your pipeline and network. It calls a local .NET backend which reads and writes a Google Sheet.

**Two things it tracks:**
- **Leads** — companies and opportunities in your pipeline
- **Connectors** — people in your network who can refer or introduce leads

---

## Tech Stack

| Layer | Choice |
|---|---|
| Interface | Custom GPT (ChatGPT) with Actions |
| Backend | .NET 10 (C#), ASP.NET Core Minimal API |
| Data | Google Sheets (Google.Apis.Sheets.v4) |
| Auth | Bearer token (API key in request header) |
| Dedup | FuzzySharp (85% match threshold) |
| Tunnel | ngrok free static domain |

---

## Project Structure

```
LeadTracker/
├── LeadTracker.Api/
│   ├── Auth/
│   │   └── BearerTokenMiddleware.cs   # validates API token on every request
│   ├── Config/
│   │   └── AppConfig.cs               # loads env vars
│   ├── Endpoints/
│   │   └── SheetEndpoints.cs          # GET /sheet/read, POST /sheet/append, POST /sheet/update, POST /sheet/add-note
│   ├── Models/
│   │   ├── Lead.cs                    # 33-column record + row mapping
│   │   ├── Connector.cs               # 33-column record + row mapping
│   │   ├── NoteEntry.cs               # record NoteEntry(Text, Timestamp)
│   │   ├── AppendRequest.cs           # POST /sheet/append body
│   │   ├── UpdateRequest.cs           # POST /sheet/update body
│   │   └── AddNoteRequest.cs          # POST /sheet/add-note body
│   ├── Services/
│   │   ├── SheetsService.cs           # Google Sheets client (read/append/update)
│   │   ├── DedupService.cs            # fuzzy duplicate detection
│   │   ├── NotesService.cs            # writes notes; triggers consolidation when all 10 slots full
│   │   └── IdGenerator.cs             # generates L-001, C-001 style IDs
│   └── .env                           # local secrets (gitignored)
├── LeadTracker.Api.Tests/
│   ├── IdGeneratorTests.cs
│   ├── DedupServiceTests.cs
│   └── ModelMappingTests.cs
├── docs/
│   ├── openapi-action.yaml            # Custom GPT Action schema
│   ├── gpt-system-prompt.md           # Custom GPT Instructions (paste into ChatGPT)
│   └── journal.template.md            # scaffold for your local session journal (see setup)
├── start.sh                           # starts API + ngrok tunnel together
└── README.md
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [ngrok](https://ngrok.com/) with a free account and static domain
- A Google Cloud service account with Sheets API access
- A Google Sheet with two tabs: **Leads** and **Connectors**
- A ChatGPT Plus account (required to create Custom GPTs)

---

## First-Time Setup

### 1. Google Sheet

Create a Google Sheet with two tabs named exactly `Leads` and `Connectors`.

Add headers to **row 1** of each tab:

**Leads** (33 columns):
```
Lead ID | Company Name | Contact Name | Contact Role | Status | Source Type | Source Connector ID | Source Name |
Note 1 Text | Note 1 Timestamp | Note 2 Text | Note 2 Timestamp | Note 3 Text | Note 3 Timestamp |
Note 4 Text | Note 4 Timestamp | Note 5 Text | Note 5 Timestamp | Note 6 Text | Note 6 Timestamp |
Note 7 Text | Note 7 Timestamp | Note 8 Text | Note 8 Timestamp | Note 9 Text | Note 9 Timestamp |
Note 10 Text | Note 10 Timestamp |
Next Step | Follow-up Date | Estimated Opportunity Size | Date Created | Last Updated
```

**Connectors** (33 columns):
```
Connector ID | Name | Company | Title | Relationship Type | Strength of Relationship |
Relevant Network | Industries | Geography | Last Contact Date | Next Follow-up Date |
Note 1 Text | Note 1 Timestamp | Note 2 Text | Note 2 Timestamp | Note 3 Text | Note 3 Timestamp |
Note 4 Text | Note 4 Timestamp | Note 5 Text | Note 5 Timestamp | Note 6 Text | Note 6 Timestamp |
Note 7 Text | Note 7 Timestamp | Note 8 Text | Note 8 Timestamp | Note 9 Text | Note 9 Timestamp |
Note 10 Text | Note 10 Timestamp |
Date Created | Last Updated
```

### Notes behavior

Each record has 10 note slots. Every slot is a pair of columns: `Note N Text` and `Note N Timestamp`.

- `POST /sheet/add-note` writes to the **next empty slot** in order (Note 1 → Note 2 → … → Note 10).
- When **all 10 slots are filled**, the backend automatically consolidates: all 10 notes are combined into a single structured summary written into **Note 1**; slots 2–10 are cleared; then the new note that triggered consolidation is written to **slot 2**.
- Notes are write-only through `add-note` — never through `updateRecord`.

### 2. Google Cloud Service Account

1. Go to [console.cloud.google.com](https://console.cloud.google.com)
2. Create a project → enable the **Google Sheets API**
3. Create a **Service Account** → generate a JSON key → download it
4. Share your Google Sheet with the service account email (Editor access)
5. Place the credentials JSON file in the project root (it is gitignored)

### 3. Configure `.env`

Edit `LeadTracker.Api/.env`:

```
API_TOKEN=your-secret-token-here
GOOGLE_SHEET_ID=your-google-sheet-id-here
GOOGLE_CREDS_PATH=../your-credentials-file.json
```

- `API_TOKEN` — any strong random string; you'll use this in the Custom GPT auth config
- `GOOGLE_SHEET_ID` — the long ID from your Sheet URL: `https://docs.google.com/spreadsheets/d/THIS_PART/edit`
- `GOOGLE_CREDS_PATH` — path to your service account JSON file (relative to `LeadTracker.Api/`)

### 4. ngrok

Install ngrok for your platform from [ngrok.com/download](https://ngrok.com/download), then:

```bash
ngrok config add-authtoken <your-ngrok-authtoken>
```

Claim your free static domain at [dashboard.ngrok.com](https://dashboard.ngrok.com) → **Cloud Edge → Domains**.

Update the `servers.url` in `docs/openapi-action.yaml` with your static domain:

```yaml
servers:
  - url: https://your-static-domain.ngrok-free.app
```

### 5. Session Journal

`docs/journal.md` is gitignored — it is your local session memory and should not be committed.

```bash
cp docs/journal.template.md docs/journal.md
```

If you use Claude Code, this file is how it tracks project state across sessions. Run the above once after cloning and keep the file local.

### 6. Custom GPT

1. Go to [chatgpt.com](https://chatgpt.com) → your profile → **My GPTs → Create**
2. Go to the **Configure** tab
3. Paste the contents of `docs/gpt-system-prompt.md` into the **Instructions** field
4. Scroll to **Actions → Create new action**
5. Paste the contents of `docs/openapi-action.yaml` into the schema editor
6. Set **Authentication**: Type = `API Key`, Auth type = `Bearer`, Key = your `API_TOKEN`
7. Save

---

## Running Locally

```bash
./start.sh
```

This starts the .NET API and the ngrok tunnel together. `Ctrl+C` stops both.

> **Note:** `Ctrl+C` kills the ngrok tunnel but the `dotnet` process may keep running in the background on port 5030 with stale code. If you restart and get "address already in use", kill it explicitly:
> ```bash
> lsof -ti :5030 | xargs kill
> ```

To run them separately:

```bash
# Terminal 1 — API
dotnet run --project LeadTracker.Api

# Terminal 2 — tunnel
ngrok http --url=your-static-domain.ngrok-free.app 5030
```

API runs at `http://localhost:5030`. OpenAPI docs at `http://localhost:5030/openapi/v1.json` (development only).

---

## API Endpoints

All endpoints require `Authorization: Bearer <API_TOKEN>`.

| Method | Path | Description |
|---|---|---|
| `GET` | `/sheet/read?tab=Leads` | Read all leads (optional `&status=Warm` filter) |
| `GET` | `/sheet/read?tab=Connectors` | Read all connectors |
| `POST` | `/sheet/append` | Add a new lead or connector (fuzzy dedup runs first) |
| `POST` | `/sheet/update` | Update an existing record by ID |
| `POST` | `/sheet/add-note` | Append a note to a record; consolidates when all 10 slots are full |

Duplicate detection returns `409` with `{ "duplicate_found": true, "existing": {...} }`. Pass `"force": true` in the append body to bypass.

---

## Running Tests

```bash
dotnet test
```

27 tests covering ID generation, fuzzy dedup, and model row mapping.

---

## Security Notes

- Never commit `LeadTracker.Api/.env` (gitignored)
- Never commit the Google service account credentials JSON (gitignored via `*.json` exclusion, except `appsettings*.json`)
- The ngrok tunnel only needs to be active during Custom GPT usage — shut it down when not in use
- Rotate `API_TOKEN` by updating `.env` and the Custom GPT Action auth config

---

## License

This project is source-available for reference and personal use. It is not licensed for redistribution or commercial use.
