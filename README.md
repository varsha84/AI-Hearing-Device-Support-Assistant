# AI Hearing Device Support Assistant

> An Agentic AI system that connects **Claude Desktop** to a live **.NET 8 Web API + EF Core + SQLite** database using the **Model Context Protocol (MCP)**.
> Audiologists type plain English — Claude calls the right tools, queries live patient data, and takes automated actions.

---

## Quick Start — Clone and Run

```bash
# 1. Clone the repository
git clone https://github.com/YOUR_USERNAME/AI-Hearing-Device-Support-Assistant.git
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

### Set up Python MCP Server

```bash
cd hearing-mcp

# Create virtual environment
python -m venv venv

# Activate (Windows)
venv\Scripts\activate

# Activate (macOS/Linux)
source venv/bin/activate

# Install dependencies
pip install -r requirements.txt

# Test Layer 2 -> Layer 3 connection
python test_chat.py
```

### Connect Claude Desktop

Copy `claude_desktop_config.json` to your Claude Desktop config location and update the paths:

**Windows:**
```
%APPDATA%\Claude\claude_desktop_config.json
```
OR (Windows Store version):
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

Restart Claude Desktop -> click **Chat** tab -> look for **hammer icon**.

---

## Architecture

```
Claude Desktop  (Layer 1 — AI Client)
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
+-- hearing-mcp/                        Python MCP Server
|   +-- server.py                       10 MCP tools
|   +-- api_client.py                   HTTP wrapper for .NET API
|   +-- test_chat.py                    Layer test + interactive AI chat
|   +-- requirements.txt
|
+-- HearingAssistant.sln                Visual Studio solution
+-- claude_desktop_config.json          Claude Desktop config template
+-- .gitignore
+-- README.md
```

---

## Prerequisites

| Tool | Version | Check |
|------|---------|-------|
| .NET SDK | 8.0+ | `dotnet --version` |
| Python | 3.10+ | `python --version` |
| Claude Desktop | Latest | claude.ai/download |
| Visual Studio | 2022 | or VS Code + C# kit |

---

## Database — Auto-Created on First Run

**No manual database setup needed.**

When you run `dotnet run` for the first time:
1. EF Core creates `hearing-assistant.db` automatically
2. The seeder inserts 25 patients across Europe with realistic data
3. 40+ hearing devices are created (Oticon, Phonak, Signia, Widex, ReSound)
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
- **Python MCP Server** (FastMCP)
- **Claude AI** (Anthropic)
- **Swagger / OpenAPI**

---

## Common Issues

**Hammer icon not showing in Claude Desktop**
- Check the config file path is correct for your OS
- Use double backslashes `\\` in JSON on Windows
- Fully quit Claude Desktop from system tray (not just close window)
- Enable Developer Settings in Claude Desktop to read the connection log

**spawn uv ENOENT error**
- Use the full `python.exe` path in config instead of `uv`
- Run `where python` in your venv terminal to get the exact path

**Cowork vs Chat mode**
- MCP tools only work in **Chat** mode
- Click the Chat tab at the top of Claude Desktop

**ConnectionRefusedError from Python**
- The .NET API is not running on port 5000
- Switch VS 2022 profile from IIS Express to **HearingAssistant.API** and press F5

---

## License

MIT — free to use, modify, and share.
