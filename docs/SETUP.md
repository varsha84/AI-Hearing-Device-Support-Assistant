# Setup Guide, AI Hearing Device Support Assistant

[Back to the main README](../README.md)

> An Agentic AI system that connects **Claude Desktop** to a live **.NET 8 Web API + EF Core + SQLite** database using the **Model Context Protocol (MCP)**.
> Audiologists type plain English — Claude calls the right tools, queries live patient data, and takes automated actions.

All patient data is **synthetic** (created by a seeder). No real patient data is used.

---

## Quick Start — Clone and Run

```bash
# 1. Clone the repository
git clone https://github.com/varsha84/AI-Hearing-Device-Support-Assistant.git
cd AI-Hearing-Device-Support-Assistant
```

### Run the .NET API

```bash
cd HearingAssistant.API
dotnet run
```

The database (`hearing-assistant.db`) is **created and seeded automatically** on first run.
25 patients and 40+ devices are inserted with no manual steps needed.

Verify at: **http://localhost:5000/swagger**

Leave this window open. The API must keep running while you ask questions.

### Set up Python MCP Server

```bash
cd hearing-mcp

# Create virtual environment (Python 3.12 recommended; very new versions such as 3.14 can cause install problems)
py -3.12 -m venv venv

# Activate (Windows)
venv\Scripts\activate

# Activate (macOS/Linux)
source venv/bin/activate

# Install dependencies
pip install -r requirements.txt

# Test Layer 2 -> Layer 3 connection
python test_chat.py
```

You should see `All layers working!`.

> **Important:** `requirements.txt` pins `mcp[cli]>=1.0.0,<2`.
> The newer mcp 2.x renamed `FastMCP`, and `server.py` fails with
> `No module named 'mcp.server.fastmcp'`. If you see that error, run `pip install "mcp[cli]<2"` in the venv.

### Connect Claude

Use **one** of the two options below.

#### Option A — Claude Code (tested, also works inside the Claude Desktop **Code** tab)

```bash
npm install -g @anthropic-ai/claude-code
claude auth login
claude mcp add --scope user hearing-assistant -- "C:\Projects\AI-Hearing-Device-Support-Assistant\hearing-mcp\venv\Scripts\python.exe" "C:\Projects\AI-Hearing-Device-Support-Assistant\hearing-mcp\server.py"
claude mcp list
```

`claude mcp list` should show `hearing-assistant ... Connected`.
Change the two paths to where you cloned the project.

Then ask a question in one of two ways:

```bash
claude -p "Which devices have battery below 15%?" --allowedTools "mcp__hearing-assistant"
```

or open Claude Desktop -> click the **`</>` Code** icon -> **New** -> environment **This computer** ->
choose the project folder -> type your question.

#### Option B — Claude Desktop config file

Copy `claude_desktop_config.json` to your Claude Desktop config location and update the paths:

**Windows (standard installer):**
```
%APPDATA%\Claude\claude_desktop_config.json
```
OR (Windows Store / MSIX version — check with `dir %LOCALAPPDATA%\Packages | findstr /i claude`):
```
%LOCALAPPDATA%\Packages\Claude_pzs8sxrjxfjjc\LocalCache\Roaming\Claude\claude_desktop_config.json
```

**macOS:**
```
~/Library/Application Support/Claude/claude_desktop_config.json
```

Update the paths in the config:
```json
{
  "mcpServers": {
    "hearing-assistant": {
      "command": "C:\\Projects\\AI-Hearing-Device-Support-Assistant\\hearing-mcp\\venv\\Scripts\\python.exe",
      "args": [
        "C:\\Projects\\AI-Hearing-Device-Support-Assistant\\hearing-mcp\\server.py"
      ]
    }
  }
}
```

Fully quit Claude Desktop (system tray, or End task in Task Manager) and reopen it.
Start a new chat and look for `hearing-assistant` in the tools menu.

> On Claude Desktop 6.x the Settings menu may not show a Developer section, and servers from the
> config file may not load in the Chat tab. In that case use **Option A** (it worked on this setup).

---

## Architecture — the 4 layers

```
Claude Desktop / Claude Code  (Layer 1 — AI Client)
      |  MCP Protocol
      v
Python MCP Server  (Layer 2 — 10 tools)
      |  HTTP REST
      v
ASP.NET Web API  (Layer 3 — .NET 8 + EF Core)
      |  EF Core
      v
SQLite Database  (Layer 4 — auto-created)
```

**Simple analogy — a restaurant**

| Restaurant | This project |
|---|---|
| Customer who orders in plain words | The audiologist typing English into Claude |
| Waiter who knows the menu | Claude (Layer 1) + the MCP server (Layer 2) |
| Kitchen that does the real work | The .NET API (Layer 3) |
| Pantry where the ingredients are stored | The SQLite database (Layer 4) |

The customer never enters the kitchen. Claude never touches the database directly — it can only use the 10 tools that the MCP server offers.

### Layer 1 — AI Client (Claude Desktop or Claude Code)

- **What it does:** reads the user's question in plain English, decides which tool to call, calls it with the right values, and writes the final answer in readable form (tables, summaries, suggestions).
- **How it knows the tools:** when it starts, it asks the MCP server for the tool list. Each tool has a name, a description and parameters (they come from the Python function name, docstring and arguments in `server.py`).
- **It never sees the database or the API.** It only sees the tool names and the results the tools return.
- **Where it is configured:** `claude mcp add ...` (Claude Code) or `claude_desktop_config.json` (Claude Desktop).
- **Who starts the MCP server:** the client starts `server.py` itself as a background process. You do **not** run `server.py` by hand during normal use.

### Layer 2 — Python MCP Server (`hearing-mcp/`)

- **What it does:** translates "Claude wants to run `get_patient('P001')`" into a normal HTTP request to the .NET API, and sends the JSON answer back to Claude.
- **Files:**
  - `server.py` — defines the 10 tools with `@mcp.tool()` (FastMCP). The docstring of each function is what Claude reads to understand the tool.
  - `api_client.py` — small wrapper around `requests` that calls the API. The API address comes from the environment variable `HEARING_ASSISTANT_API_URL` (default `http://localhost:5000/api`), timeout 10 seconds.
  - `test_chat.py` — tests Layer 2 -> Layer 3 without Claude.
- **Errors are returned as data:** if the API is down, the tool returns `{"error": ...}` instead of crashing, so Claude can explain the problem.
- **Talks to the client over:** stdio (standard input/output), started by the client.

### Layer 3 — ASP.NET Web API (`HearingAssistant.API/`)

- **What it does:** the real business logic — finds patients and devices, calculates battery status and wear-time compliance, finds overdue maintenance, creates appointments and tickets.
- **Tech:** .NET 8, ASP.NET controllers, Entity Framework Core 8, Swagger/OpenAPI.
- **Controllers:** `PatientsController`, `DevicesController`, and `TicketsController.cs` (which contains the Appointments, Support Tickets and Service Tickets controllers).
- **`Program.cs`:** sets up Swagger, CORS, the database connection, and on startup creates the database and runs the seeder.
- **Address:** `http://localhost:5000` (set in `appsettings.json`). Swagger UI is at `/swagger`.
- **Nothing AI-specific here.** It is a normal REST API that you can also test by hand in Swagger.

### Layer 4 — SQLite Database (`hearing-assistant.db`)

- **What it holds:** patients, devices, appointments, support tickets, service tickets and maintenance records (6 tables, defined in `HearingAssistantDbContext.cs`).
- **Created automatically:** `EnsureCreated()` builds the file on first run and `HearingAssistantSeeder.cs` inserts 25 patients and 40+ devices (mostly Oticon and GN ReSound, plus some Widex).
- **Where:** a single file next to the API. The path comes from `appsettings.json` (`Data Source=hearing-assistant.db`).
- **Not in Git:** `*.db` files are excluded by `.gitignore`, so every developer gets a fresh database.

### One question travelling through all 4 layers

Question: **"Which devices have battery below 15%?"**

1. **Layer 1:** Claude picks the tool `get_low_battery_alerts` and sets `threshold = 15`.
2. **Layer 2:** `server.py` runs `get_low_battery_alerts(15)`, which calls `GET /api/devices/alerts/low-battery?threshold=15`.
3. **Layer 3:** `DevicesController` asks Entity Framework for active devices below 15%, joins the patient details and sorts from lowest to highest.
4. **Layer 4:** SQLite returns the matching rows.
5. **Back up the chain:** rows -> JSON -> tool result -> Claude writes the answer as a table with device, patient and audiologist.

You can check any answer by calling the same endpoint in Swagger. The numbers must match.

---

## The 10 MCP Tools

| Tool | Endpoint | Purpose |
|------|----------|---------|
| `get_patient()` | GET /api/patients/{code} | Full patient profile |
| `get_device_status()` | GET /api/devices/{code} | Active/faulty + alerts |
| `get_battery_status()` | GET /api/devices/{code}/battery | Battery level + recommendation |
| `get_low_battery_alerts()` | GET /api/devices/alerts/low-battery | Clinic-wide battery sweep |
| `get_device_usage()` | GET /api/devices/{code}/usage | Daily wear hours + compliance |
| `schedule_maintenance()` | POST /api/appointments | Book clinic appointment |
| `create_support_ticket()` | POST /api/tickets/support | Log patient issue |
| `get_upcoming_appointments()` | GET /api/appointments/upcoming | Clinic schedule |
| `get_connectivity_issues()` | GET /api/devices/alerts/connectivity | Bluetooth fault sweep |
| `get_maintenance_due()` | GET /api/devices/alerts/maintenance-due | Service overdue sweep |

---

## Project Structure

```
AI-Hearing-Device-Support-Assistant/
|
+-- HearingAssistant.API/               .NET 8 Web API
|   +-- Controllers/
|   |   +-- PatientsController.cs
|   |   +-- DevicesController.cs
|   |   +-- TicketsController.cs
|   |   +-- AskController.cs          Free web demo: POST /api/ask (keyword rules, no AI)
|   +-- wwwroot/
|   |   +-- index.html                Live demo chat page (served at /)
|   +-- Models/
|   |   +-- Patient.cs
|   |   +-- Device.cs
|   |   +-- Supporting.cs
|   +-- Data/
|   |   +-- HearingAssistantDbContext.cs   EF Core DbContext (6 tables)
|   |   +-- HearingAssistantSeeder.cs      Seeds 25 patients + 40+ devices
|   +-- HearingAssistant.API.csproj
|   +-- Program.cs
|   +-- appsettings.json
|
+-- hearing-mcp/                        Python MCP Server (runs locally)
|   +-- server.py                       10 MCP tools
|   +-- api_client.py                   HTTP wrapper for .NET API
|   +-- test_chat.py                    Layer test + interactive AI chat
|   +-- requirements.txt                (mcp pinned below version 2)
|
+-- Dockerfile                          Builds the .NET API for Render
+-- .dockerignore
+-- HearingAssistant.sln                Visual Studio solution
+-- claude_desktop_config.json          Claude Desktop config template
+-- .gitignore
+-- README.md
```

---

## Prerequisites

| Tool | Version | Check |
|------|---------|-------|
| .NET SDK | 8.0+ (the project targets .NET 8; if you only have SDK 9, also install 8) | `dotnet --list-sdks` |
| Python | 3.10 – 3.12 (3.12 recommended) | `py -3.12 --version` |
| Claude Desktop | Latest | claude.ai/download |
| Claude Code (Option A) | Latest (needs Node.js 18+) | `claude --version` |
| Visual Studio | 2022 | or VS Code + C# kit |

---

## Database — Auto-Created on First Run

**No manual database setup needed.**

When you run `dotnet run` for the first time:
1. EF Core creates `hearing-assistant.db` automatically
2. The seeder inserts 25 patients across Europe with realistic data
3. 40+ hearing devices are created (mostly Oticon and GN ReSound, plus some Widex)
4. Appointments, tickets, and maintenance records are generated

The database file is excluded from Git via `.gitignore`.
Every developer who clones the repo gets a fresh database on first run.

---

## Real Prompts to Try

```
Get me the full profile for patient P001
```

```
Which devices have critical battery below 15%?
Create urgent support tickets for each one.
```

```
Give me a morning clinic briefing — low battery devices,
connectivity issues, and this week's appointments.
```

```
Check the daily usage compliance for device D007.
Does the patient need a follow-up call?
```

```
Which devices have Bluetooth connectivity issues?
Which devices are overdue for maintenance?
Book a maintenance appointment for P005 next Tuesday at 10:00 with Dr. Hansen, Main Clinic Room 3
```

Answers that come from the live database show a `hearing-assistant` tool call (for example "Loaded tools, used hearing-assistant").
If there is no tool call, the answer is not live data.

---

## Deploy Online (Render)

Only the .NET API is deployed online. It also serves the live demo page, so one host is enough.

| Part | Host | What is used |
|------|------|--------------|
| .NET API + SQLite + demo page | Render (Docker, free tier) | `Dockerfile` in the repo root |

**Live demo:** https://hearing-assistant-api.onrender.com/
**Swagger:** https://hearing-assistant-api.onrender.com/swagger

The Claude + MCP version (Layers 1 and 2) runs locally. See "Quick Start" at the top of this file. The online page is a simplified preview:
`POST /api/ask` matches keywords in the question (battery, Bluetooth, maintenance, appointments, a code like `P001` or `D007`) and answers from the same database. It uses no AI model, so it costs nothing to run.

### Steps on Render

1. Render -> New -> Web Service -> connect this GitHub repo.
2. Language **Docker**, branch `main`, Root Directory empty, instance type **Free ($0/month)**.
3. Add one environment variable: **Key** `Urls`, **Value** `http://0.0.0.0:10000`.
   - Why: `appsettings.json` sets `http://localhost:5000`, which only works inside the container. Render needs the app to listen on `0.0.0.0` and port `10000`. The environment variable overrides the file, so your local setup is unchanged.
4. Click **Deploy web service**. The first build takes about 5 to 10 minutes. Wait for **Live**.
5. Open `https://YOUR-SERVICE.onrender.com/` and `/swagger`.

### Updating the live site

Render has **Auto-Deploy: On Commit**. Every `git push` to `main` rebuilds and restarts the same service. No new service is needed.

### Notes

- Render's free tier sleeps after about 15 minutes. The first request after a pause can take up to a minute.
- The SQLite file is recreated and re-seeded after a restart. This is fine for a demo.
- The public page has no login. Use it with synthetic demo data only.

### Deploy problems I hit

| Problem | Cause | Fix |
|---------|-------|-----|
| "No open ports detected on 0.0.0.0" | `appsettings.json` made the app listen on `localhost:5000` only | Add the `Urls` environment variable above |
| Build stuck on "Awaiting logs" | Render queue or a stuck build | Cancel, then Manual Deploy -> Deploy latest commit |
| Render form defaults to $7/month | Paid plan preselected | Choose Free ($0/month) |

---

## Key Concept

The .NET API is completely standard — nothing AI-specific.
The MCP server is a Python wrapper that gives Claude a phone to call your existing endpoints.

```
Before MCP:  Human clicks button -> API -> Database
After MCP:   Human types English -> Claude -> MCP -> API -> Database
```

---

## Tech Stack

- **ASP.NET Web API** (.NET 8)
- **Entity Framework Core 8** + SQLite
- **Python MCP Server** (FastMCP, `mcp<2`)
- **Claude AI** (Anthropic)
- **Swagger / OpenAPI**
- **Docker, Render** (deployment)

---

## Common Issues

**Hammer icon / tools not showing in Claude Desktop**
- Check the config file path is correct for your OS and install type (standard vs Microsoft Store)
- Use double backslashes `\\` in JSON on Windows
- Fully quit Claude Desktop (system tray or Task Manager -> End task), not just close the window
- On Claude Desktop 6.x use **Option A** (`claude mcp add`) and the **Code** tab

**`claude mcp list` shows "Failed to connect"**
- Run `venv\Scripts\python.exe server.py` inside `hearing-mcp` and read the error
- `No module named 'mcp.server.fastmcp'` -> run `pip install "mcp[cli]<2"` in the venv

**`Couldn't find a project to run`**
- Run `dotnet run` inside the `HearingAssistant.API` folder, not the repo root

**`You must install .NET to run this application`**
- The project targets .NET 8. Install it: `winget install Microsoft.DotNet.SDK.8`

**spawn uv ENOENT error**
- Use the full `python.exe` path in config instead of `uv`
- Run `where python` in your venv terminal to get the exact path

**Claude says it has no such tool, or shows old numbers**
- You are in a session where the server is not loaded. Start a **New session** in the Claude Desktop Code tab (environment: This computer, folder: the project), or use `claude -p ...`
- Answers without a `hearing-assistant` tool call are not live data

**ConnectionRefusedError from Python**
- The .NET API is not running on port 5000
- Run `dotnet run` in `HearingAssistant.API` (or in VS 2022 switch the profile from IIS Express to **HearingAssistant.API** and press F5)

**Login problems in Claude Code (`Invalid code`, `Missing state parameter`)**
- Use `claude auth login`, then check with `claude auth status`
- Skip the in-app setup screen by running one-shot commands: `claude -p "..." --allowedTools "mcp__hearing-assistant"`

---

## License

MIT — free to use, modify, and share.
