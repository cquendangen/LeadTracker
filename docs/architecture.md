# LeadTracker — How It Works

## The Big Picture

You talk to a ChatGPT assistant in plain English. Behind the scenes, it talks to a small program running on your laptop, which reads and writes a Google Sheet. That's the whole system.

```
┌─────────────────────────────────────────────────────────────────────────┐
│                                                                         │
│   YOU                                                                   │
│   "Add Acme Bakery as a warm lead,                                      │
│    referred by Debbie."                                                 │
│       │                                                                 │
│       ▼                                                                 │
│  ┌─────────────────────────┐                                            │
│  │   LeadTracker GPT       │  ← Custom GPT you created in ChatGPT      │
│  │   (chatgpt.com)         │    Understands your request,              │
│  │                         │    decides what to do                     │
│  └────────────┬────────────┘                                            │
│               │                                                         │
│               │  HTTPS request + secret token                          │
│               │  (the internet)                                         │
│               ▼                                                         │
│  ┌─────────────────────────┐                                            │
│  │   ngrok Tunnel          │  ← Free service that gives your laptop    │
│  │   (public internet)     │    a public web address so ChatGPT        │
│  │                         │    can reach it                           │
│  └────────────┬────────────┘                                            │
│               │                                                         │
│               │  Forwards the request to your laptop                   │
│               ▼                                                         │
│  ┌─────────────────────────┐                                            │
│  │   .NET Backend          │  ← Small program running locally          │
│  │   (your laptop)         │    Validates the token, checks for        │
│  │   localhost:5030        │    duplicates, generates IDs,             │
│  │                         │    then talks to Google Sheets            │
│  └────────────┬────────────┘                                            │
│               │                                                         │
│               │  Google Sheets API (authenticated)                      │
│               ▼                                                         │
│  ┌─────────────────────────┐                                            │
│  │   Google Sheet          │  ← Where all your data lives              │
│  │   (google.com)          │    Two tabs:                              │
│  │                         │    • Leads (pipeline)                     │
│  │                         │    • Connectors (network)                 │
│  └─────────────────────────┘                                            │
│               │                                                         │
│               │  Data flows back up the same chain                     │
│               ▼                                                         │
│   YOU                                                                   │
│   "Done! I added Acme Bakery (L-003) as a Warm lead,                   │
│    linked to Debbie Chen (C-001)."                                      │
│                                                                         │
└─────────────────────────────────────────────────────────────────────────┘
```

---

## What Each Piece Does

### You
Talk to the GPT in plain English — no forms, no spreadsheet editing.
Examples: *"Add a lead", "Who should I reconnect with?", "Update Acme's status to Hot"*

### LeadTracker GPT (ChatGPT)
A custom AI assistant configured specifically for LeadTracker.
It understands your request, decides whether it's a Lead or Connector, checks your instructions, confirms before writing anything, then calls the backend.

### ngrok Tunnel
A free service that gives your laptop a public web address (`https://izayah-plusher-lesli.ngrok-free.dev`).
Without this, ChatGPT (on the internet) couldn't reach your backend (on your laptop).
You run this with `./start.sh` — it only needs to be active when you're using the GPT.

### .NET Backend (your laptop)
A small API program that:
- Checks the secret token on every request (security)
- Checks for near-duplicate records before adding new ones (dedup)
- Generates clean IDs like `L-001`, `C-003`
- Reads and writes the Google Sheet on your behalf

### Google Sheet
The actual database — two tabs (Leads, Connectors) that store all your data.
You can open it anytime to see or manually edit records, but you never have to.

---

## What You Need Running to Use the GPT

```
./start.sh          ← starts both the backend and the tunnel
```

That's it. Once it says "API is up", open your Custom GPT in ChatGPT and start talking.

---

## Data Flow Example

**You say:** *"Add Debbie Chen as a connector — she knows nonprofit leaders in Chicago."*

1. GPT identifies this as a **Connector** (a person, not an opportunity)
2. GPT calls `GET /sheet/read?tab=Connectors` → backend checks if Debbie already exists
3. No match found → GPT calls `POST /sheet/append` with Debbie's details
4. Backend generates ID `C-001`, sets timestamps, writes a new row to the Connectors tab
5. GPT replies: *"Added Debbie Chen (C-001) as a connector with Strong network in nonprofit / Chicago."*
