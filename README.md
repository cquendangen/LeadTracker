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
│   │   └── SheetEndpoints.cs          # GET /sheet/read, POST /sheet/append, POST /sheet/update
│   ├── Models/
│   │   ├── Lead.cs                    # 14-field record + row mapping
│   │   ├── Connector.cs               # 14-field record + row mapping
│   │   ├── AppendRequest.cs           # POST /sheet/append body
│   │   └── UpdateRequest.cs           # POST /sheet/update body
│   ├── Services/
│   │   ├── SheetsService.cs           # Google Sheets client (read/append/update)
│   │   ├── DedupService.cs            # fuzzy duplicate detection
│   │   └── IdGenerator.cs             # generates L-001, C-001 style IDs
│   └── .env                           # local secrets (gitignored)
├── LeadTracker.Api.Tests/
│   ├── IdGeneratorTests.cs
│   ├── DedupServiceTests.cs
│   └── ModelMappingTests.cs
├── docs/
│   ├── openapi-action.yaml            # Custom GPT Action schema
│   ├── gpt-system-prompt.md           # Custom GPT Instructions (paste into ChatGPT)
│   ├── journal.md                     # canonical project memory
│   └── plan.md                        # implementation plan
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

**Leads:**
```
Lead ID | Company Name | Contact Name | Contact Role | Status | Source Type | Source Connector ID | Source Name | Notes | Next Step | Follow-up Date | Estimated Opportunity Size | Date Created | Last Updated
```

**Connectors:**
```
Connector ID | Name | Company | Title | Relationship Type | Strength of Relationship | Relevant Network | Industries | Geography | Last Contact Date | Next Follow-up Date | Notes | Date Created | Last Updated
```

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

```bash
brew install ngrok
ngrok config add-authtoken <your-ngrok-authtoken>
```

Claim your free static domain at [dashboard.ngrok.com](https://dashboard.ngrok.com) → **Cloud Edge → Domains**.

Update the server URL in `docs/openapi-action.yaml` with your static domain.

### 5. Custom GPT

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

Duplicate detection returns `409` with `{ "duplicate_found": true, "existing": {...} }`. Pass `"force": true` in the append body to bypass.

---

## Running Tests

```bash
dotnet test
```

25 tests covering ID generation, fuzzy dedup, and model row mapping.

---

## Security Notes

- Never commit `LeadTracker.Api/.env` (gitignored)
- Never commit the Google service account credentials JSON (gitignored via `*.json` exclusion, except `appsettings*.json`)
- The ngrok tunnel only needs to be active during Custom GPT usage — shut it down when not in use
- Rotate `API_TOKEN` by updating `.env` and the Custom GPT Action auth config
