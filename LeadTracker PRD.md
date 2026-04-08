## **1\. Overview**

LeadTracker is a lightweight, AI-assisted CRM designed to help independent consultants manage both:

* **Active pipeline (Leads)**

* **Relationship capital (Connectors)**

The MVP leverages:

* Google Sheets as the data layer

* A Custom GPT with Actions as the primary interface

* A minimal backend API connecting GPT ↔ Google Sheets

The system goes beyond a traditional CRM by enabling users to:

Not only track leads, but also actively leverage their network to generate new opportunities.

---

## **2\. Problem Statement**

Existing tools fail independent consultants in two ways:

### **1\. Pipeline tools are too heavy**

* Salesforce / HubSpot are overbuilt and expensive

### **2\. Relationship tracking is missing**

* Most tools track **leads**, but not:

  * who can introduce you

  * who has relevant networks

  * who you should reconnect with

### **Result**

* Missed opportunities from weak network activation

* Underutilized relationships

* Reactive instead of proactive pipeline building

---

## **3\. Product Vision**

LeadTracker is:

“A relationship-aware CRM that helps you both manage your pipeline and actively generate it through your network.”

---

## **4\. Goals & Success Criteria**

### **Primary Goals**

* Enable pipeline tracking via natural language

* Enable users to activate their network for lead generation

### **Success Metrics (MVP)**

* Add lead or connector in \<10 seconds

* Retrieve pipeline or network insights instantly

* Identify at least 3 actionable follow-ups per week via GPT suggestions

* Zero manual spreadsheet usage required

---

## **5\. Target Users**

### **Primary**

* Independent consultants

* Fractional executives

* Early-stage founders doing sales

### **User Needs**

* Simple pipeline tracking

* Relationship-driven business development

* Fast, low-friction workflows

---

## **6\. MVP Scope**

### **In Scope**

* Lead management

* Connector (relationship) management

* Linking leads to connectors

* GPT-powered querying and insights

### **Out of Scope**

* Multi-user collaboration

* UI dashboard

* Email/calendar integration

* Automated outreach

---

## **7\. Data Model (Google Sheets)**

### **Tab 1: Leads**

| Column | Field | Description |
| ----- | ----- | ----- |
| A | Lead ID | Unique identifier |
| B | Company Name | Target company |
| C | Contact Name | Individual contact |
| D | Contact Role | Title |
| E | Status | Pipeline stage |
| F | Source Type | Direct / Referral / Event / etc. |
| G | Source Connector ID | Link to connector |
| H | Source Name | Human-readable reference |
| I | Notes | Free text |
| J | Next Step | Action to take |
| K | Follow-up Date | Next engagement date |
| L | Estimated Opportunity Size | Optional |
| M | Date Created | Timestamp |
| N | Last Updated | Timestamp |

---

### **Tab 2: Connectors**

| Column | Field | Description |
| ----- | ----- | ----- |
| A | Connector ID | Unique identifier |
| B | Name | Person name |
| C | Company | Organization |
| D | Title | Role |
| E | Relationship Type | e.g. coworker, advisor |
| F | Strength of Relationship | Strong / Medium / Weak |
| G | Relevant Network | Who they know |
| H | Industries | Industry exposure |
| I | Geography | Location |
| J | Last Contact Date | Last interaction |
| K | Next Follow-up Date | Planned outreach |
| L | Notes | Context |
| M | Date Created | Timestamp |
| N | Last Updated | Timestamp |

---

### **(Optional Future) Tab 3: Introductions**

Used to track:

* intro requests

* intro outcomes

* relationship-to-lead mapping

---

## **8\. Core Product Behavior**

### **Entity Types**

#### **Leads**

* Direct opportunities

* Potential clients

* Revenue pipeline

#### **Connectors**

* People who may introduce or refer leads

* Relationship capital

---

## **9\. Functional Requirements**

### **9.1 Create Lead**

* Parse natural language into structured data

* Optionally link to a connector

**Example**

“Add Acme Bakery as a warm lead. Debbie may know the owner.”

**Behavior**

* Create lead

* Attempt to match Debbie in Connectors

* Link if found, else ask to create

---

### **9.2 Create Connector**

* Store relationship data

**Example**

“Add Debbie as someone who knows small business owners in Chicago.”

---

### **9.3 Read / Query Leads**

* Filter by:

  * status

  * recency

  * referral vs direct

---

### **9.4 Read / Query Connectors**

* Filter by:

  * network access

  * industry

  * relationship strength

---

### **9.5 Update Records**

* Update:

  * lead status

  * notes

  * follow-ups

  * connector engagement

---

### **9.6 Pipeline Summary**

* Count by stage

* Highlight:

  * stale leads

  * leads without next steps

  * leads without connectors

---

### **9.7 Network Insights (Key Differentiator)**

#### **Examples**

**Prompt**

“Who do I know that can connect me to nonprofit leaders?”

**GPT Behavior**

* Search Connectors

* Rank by:

  * network relevance

  * relationship strength

  * recency

---

**Prompt**

“Who should I reconnect with to generate leads?”

**GPT Behavior**

* Identify:

  * strong relationships

  * high-value networks

  * stale contacts

---

**Prompt**

“Which leads have warm intro paths?”

**GPT Behavior**

* Join Leads \+ Connectors

* Highlight referral-backed opportunities

---

## **10\. GPT Behavior & Instructions**

### **Entity Classification Rules**

* Leads \= opportunities

* Connectors \= relationship sources

* Never confuse the two

---

### **Decision Logic**

* Company/opportunity → Lead

* Person with network → Connector

* If both → link them

---

### **Write Rules**

* Always confirm before write

* Avoid duplicates

* Prefer linking to existing connector

---

### **Insight Generation**

GPT should combine:

* pipeline status

* relationship strength

* network relevance

* recency

---

## **11\. System Architecture**

User → GPT → Action → Backend API → Google Sheets → Response → GPT → User

---

## **12\. API Design**

### **Backend Stack**

* Language: C\# / .NET 10

* Framework: ASP.NET Core Minimal API

* Google Sheets client: Google.Apis.Sheets.v4 (.NET SDK)

* Fuzzy dedup: FuzzySharp NuGet package

### **Endpoints**

* `GET /sheet/read`

* `POST /sheet/append`

* `POST /sheet/update`

Backend responsibilities:

* validation

* deduplication

* mapping connectors ↔ leads

---

## **13\. Non-Functional Requirements**

### **Performance**

* \<2–3s response time

### **Reliability**

* Retry logic

* structured error handling

### **Security**

* Google credentials stored in backend only

* API protected with token

### **Hosting**

* Backend runs locally on developer machine

* Cloudflare Tunnel provides a stable, permanent public URL for Custom GPT Actions (free tier)

* Tunnel only needs to be active during Custom GPT usage

---

## **14\. Risks & Mitigations**

| Risk | Mitigation |
| ----- | ----- |
| Duplicate connectors | Dedup logic |
| Wrong linking | Confirmation step |
| GPT confusion between entities | Strong instruction rules |
| Over-complex schema | Start with 2 tabs only |

---

## **15\. Roadmap**

### **Phase 2**

* Intro tracking (3rd tab)

* Relationship scoring

* Suggested outreach prompts

### **Phase 3**

* Email/calendar integration

* Reminder automation

* Smart follow-ups

### **Phase 4**

* Full CRM (database \+ UI)

* Multi-user

* Pipeline analytics

---

## **16\. Success Vision**

LeadTracker becomes:

“An AI-powered relationship CRM that doesn’t just track opportunities — it actively helps you create them.”

