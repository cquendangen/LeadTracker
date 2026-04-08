# LeadTracker Backend — Implementation Plan

## Overview

A lightweight Python/FastAPI backend that sits between the Custom GPT and Google Sheets.
It exposes three core endpoints, handles validation/deduplication, and manages connector↔lead linking.

---

## Stack

| Layer | Choice | Reason |
|---|---|---|
| Language | C# / .NET 10 | Strongly typed, fast, excellent for REST APIs |
| Framework | ASP.NET Core Minimal API | Lightweight, auto-generates OpenAPI spec (needed for Custom GPT Actions) |
| Google Sheets | `Google.Apis.Sheets.v4` | Official Google .NET client library |
| Auth | Bearer token (env var) | Matches Custom GPT Action auth model |
| Hosting | Local + Cloudflare Tunnel (free) | Runs on your machine, stable public URL for Custom GPT Actions |

---

## Project Structure

```
LeadTracker/
├── LeadTracker.sln
└── LeadTracker.Api/
    ├── Program.cs                        # App entrypoint, middleware, route registration
    ├── LeadTracker.Api.csproj
    ├── appsettings.json                  # Non-secret config (logging, etc.)
    ├── appsettings.Development.json      # Local dev overrides
    ├── .env.example                      # Template — never commit actual .env
    ├── Endpoints/
    │   ├── ReadEndpoint.cs               # GET /sheet/read
    │   ├── AppendEndpoint.cs             # POST /sheet/append
    │   └── UpdateEndpoint.cs             # POST /sheet/update
    ├── Services/
    │   ├── SheetsService.cs              # Google Sheets client + raw read/write helpers
    │   ├── LeadService.cs                # Lead-specific logic (dedup, validation, ID gen)
    │   └── ConnectorService.cs           # Connector-specific logic (dedup, validation, ID gen)
    ├── Models/
    │   ├── Lead.cs                       # Lead request/response records
    │   ├── Connector.cs                  # Connector request/response records
    │   ├── AppendRequest.cs              # POST /sheet/append body
    │   ├── UpdateRequest.cs              # POST /sheet/update body
    │   └── ReadResult.cs                 # Shared response wrapper
    ├── Auth/
    │   └── BearerTokenMiddleware.cs      # Bearer token verification
    └── Config/
        └── AppConfig.cs                  # Env var loading (API token, Sheet ID, creds path)
└── docs/
    └── journal.md                        # Session journal (per CLAUDE.md rules)
```

---

## API Endpoints

### `GET /sheet/read`

Reads rows from either the Leads or Connectors tab with optional filtering.

**Query params:**
| Param | Type | Required | Description |
|---|---|---|---|
| `tab` | `leads` \| `connectors` | yes | Which sheet tab to read |
| `status` | string | no | Filter leads by status |
| `source_type` | string | no | Filter leads by source type |
| `strength` | string | no | Filter connectors by relationship strength |
| `industry` | string | no | Filter connectors by industry |
| `stale_days` | int | no | Return records with no contact/follow-up in N days |
| `limit` | int | no | Cap number of returned rows (default: 50) |

**Returns:** JSON array of matching records with all columns populated.

---

### `POST /sheet/append`

Appends a new Lead or Connector row.

**Body:**
```json
{
  "tab": "leads" | "connectors",
  "data": { ...field values... }
}
```

**Lead fields:**
- `company_name` (required)
- `contact_name`, `contact_role`, `status`, `source_type`
- `source_connector_id`, `source_name`, `notes`, `next_step`
- `follow_up_date`, `estimated_opportunity_size`

**Connector fields:**
- `name` (required)
- `company`, `title`, `relationship_type`, `strength`
- `relevant_network`, `industries`, `geography`
- `last_contact_date`, `next_follow_up_date`, `notes`

**Backend behavior:**
1. Auto-generate Lead ID (`L-001`, `L-002`...) or Connector ID (`C-001`, `C-002`...)
2. Run dedup check: flag if similar name already exists, return existing record for confirmation
3. Auto-populate `date_created` and `last_updated` timestamps
4. If `source_connector_id` provided on a lead, validate it exists in Connectors tab

**Returns:** The full created record including auto-generated ID.

---

### `POST /sheet/update`

Updates one or more fields on an existing record by ID.

**Body:**
```json
{
  "tab": "leads" | "connectors",
  "id": "L-001",
  "fields": {
    "status": "Proposal Sent",
    "next_step": "Follow up after demo",
    "follow_up_date": "2026-04-01"
  }
}
```

**Backend behavior:**
1. Look up row by ID in the specified tab
2. Return 404 if not found
3. Merge new field values into existing row
4. Always update `last_updated` timestamp
5. Write back to exact row position in sheet

**Returns:** The full updated record.

---

## Deduplication Logic

### Leads
- Check `company_name` for fuzzy match (>85% similarity) against existing leads using `FuzzySharp` NuGet package
- If match found: return `{ "duplicate_found": true, "existing": {...} }` with HTTP 409
- GPT confirms with user before retrying with `force: true` to bypass

### Connectors
- Check `name` for fuzzy match (>85% similarity) against existing connectors
- Same 409 pattern as leads

---

## Google Sheets Column Mapping

### Leads tab (matches PRD §7)
```
A=lead_id, B=company_name, C=contact_name, D=contact_role,
E=status, F=source_type, G=source_connector_id, H=source_name,
I=notes, J=next_step, K=follow_up_date, L=estimated_opportunity_size,
M=date_created, N=last_updated
```

### Connectors tab (matches PRD §7)
```
A=connector_id, B=name, C=company, D=title,
E=relationship_type, F=strength, G=relevant_network, H=industries,
I=geography, J=last_contact_date, K=next_follow_up_date, L=notes,
M=date_created, N=last_updated
```

---

## Auth

- All endpoints require: `Authorization: Bearer <API_TOKEN>`
- Token stored as env var `API_TOKEN`
- Return `401` if missing or invalid

---

## Environment Variables

```
API_TOKEN=<secret token for Custom GPT to use>
GOOGLE_SHEET_ID=<the spreadsheet ID from the URL>
GOOGLE_CREDS_PATH=./credentials.json   # service account JSON
```

---

## Error Handling

| Scenario | HTTP Status | Response |
|---|---|---|
| Invalid auth token | 401 | `{ "error": "Unauthorized" }` |
| Missing required field | 422 | FastAPI validation error |
| Tab not found / wrong name | 400 | `{ "error": "Invalid tab" }` |
| Record ID not found | 404 | `{ "error": "Record not found" }` |
| Duplicate detected | 409 | `{ "duplicate_found": true, "existing": {...} }` |
| Sheets API failure | 502 | `{ "error": "Upstream error", "detail": "..." }` |

---

## OpenAPI / Custom GPT Integration

FastAPI auto-generates an OpenAPI spec at `/openapi.json`.
This spec will be used directly when configuring Custom GPT Actions.
The API token will be set as a Bearer token in the GPT Action auth settings.

---

## Hosting: Local + Cloudflare Tunnel

The API runs on your machine (`localhost:5000`). Cloudflare Tunnel exposes it via a stable, permanent public URL at no cost — no URL changes between sessions, no account tier limits.

**One-time setup (done after the API is built and tested locally):**
1. Install `cloudflared` CLI
2. Authenticate with a free Cloudflare account
3. Create a named tunnel: `cloudflared tunnel create leadtracker`
4. Configure it to point to `localhost:5000`
5. Start the tunnel: `cloudflared tunnel run leadtracker`
6. Cloudflare assigns a permanent URL (e.g. `https://leadtracker.<your-domain>.workers.dev` or a generated subdomain)
7. Paste that URL into the Custom GPT Actions config — never needs to change again

The tunnel only needs to be running when you're actively using the Custom GPT.

---

## Build Order

1. **Project scaffold** — `dotnet new` solution + minimal API project, NuGet packages, `AppConfig.cs`, `BearerTokenMiddleware.cs`
2. **Google Sheets service** — `SheetsService.cs` (connect via service account, read tab, append row, update row by index)
3. **Models** — C# records for Lead, Connector, AppendRequest, UpdateRequest
4. **Read endpoint** — `GET /sheet/read` with filtering
5. **Append endpoint** — `POST /sheet/append` with dedup + ID gen
6. **Update endpoint** — `POST /sheet/update`
7. **Local testing** — verify against real Google Sheet
8. **Cloudflare Tunnel setup** — install `cloudflared`, create tunnel, get stable public URL
9. **Wire up Custom GPT** — paste public URL + API token into GPT Actions config

---

## Risks & Assumptions

| Item | Detail |
|---|---|
| Google credentials | Assuming service account JSON is already downloaded and the sheet is shared with the service account email |
| Sheet structure | Assuming the Google Sheet already has "Leads" and "Connectors" tabs with headers matching PRD §7 |
| Fuzzy dedup | Using `FuzzySharp` NuGet package — acceptable for MVP, may need tuning on names |
| Hosting | Railway free tier has ~500 hours/month; fine for solo use MVP |
| No rate limiting | Acceptable for MVP (single user, single GPT) |
