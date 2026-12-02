# AI Hearing Device Support Assistant

**Ask questions about hearing-aid patients and devices in plain English. Claude calls real tools, reads a live database, and takes actions such as booking appointments and creating support tickets.**

Built with the **Model Context Protocol (MCP)**, a **.NET 8 Web API**, **Entity Framework Core** and **SQLite**.
All patient data is **synthetic**. No real patient data is used. The sample devices are mostly **GN ReSound** and **Oticon** models.

**Live demo:** https://hearing-assistant-api.onrender.com/
A simplified web preview that answers common questions from the live API using keyword rules. It runs on a free server, so the first request can take up to a minute while it wakes up. The full natural-language version runs through Claude and MCP, as shown below.

**API docs (Swagger):** https://hearing-assistant-api.onrender.com/swagger

---

## The problem

Clinic staff normally click through several screens to find a patient, check a device's battery, see who is overdue for service, or book a follow-up.
This project lets an audiologist simply type the question. Claude picks the right tool, queries the live clinic data, and answers.

## Example

> **You:** Which devices have battery below 20%?
>
> **Claude** (calls `get_low_battery_alerts` on the MCP server):

| Device | Model | Side | Battery | Patient | Audiologist |
|---|---|---|---|---|---|
| D032 | Oticon Real 1 RITE | Right | 13% | Anders Karlsson (P018) | Dr. Priya Nair |
| D023 | Oticon More 1 miniRITE R | Left | 14% | Oskar Gustafsson (P014) | Dr. Michael Bauer |
| D017 | GN ReSound OMNIA 9 RIC | Right | 16% | Henrik Lindqvist (P010) | Dr. Emma Walsh |
| D005 | Widex Moment Sheer 440 | Right | 17% | Maria Christensen (P003) | Dr. James Carter |
| D012 | GN ReSound LiNX Quattro 9 | Right | 17% | Emma Holm (P007) | Dr. Michael Bauer |

The answer comes from the database, not from the model's memory. You can verify it by calling the same endpoint in Swagger.

<!-- Add a screenshot here when you have one: ![Claude answering a battery question](docs/images/low-battery.png) -->

---

## Architecture

```
Claude Desktop / Claude Code        Layer 1: AI client
        |  MCP protocol
        v
Python MCP server (10 tools)        Layer 2: translates tool calls into HTTP requests
        |  HTTP REST
        v
ASP.NET Web API (.NET 8, EF Core)   Layer 3: business logic
        |  EF Core
        v
SQLite database                     Layer 4: created and seeded automatically
```

| Layer | Role | Where |
|---|---|---|
| 1. AI client | Understands the question, chooses a tool, writes the answer | Claude Desktop or Claude Code |
| 2. MCP server | Exposes 10 tools to Claude and calls the API | `hearing-mcp/` |
| 3. Web API | Patients, devices, battery and usage rules, appointments, tickets | `HearingAssistant.API/` |
| 4. Database | 25 synthetic patients, 40+ devices, appointments and tickets | `hearing-assistant.db` (auto-created) |

The .NET API is a normal REST API with nothing AI-specific in it. The MCP server is a thin wrapper that lets Claude call the existing endpoints.

**Web demo (no AI model):** the same API also serves a small chat page at `/`. Its `POST /api/ask` endpoint reads a question, matches keywords such as "battery", "Bluetooth" or a code like `P001`, and answers from the same database. It lets anyone try the project without installing anything.

## The 10 tools

| Tool | Purpose |
|---|---|
| `get_patient` | Full patient profile |
| `get_device_status` | Active or faulty, plus alerts |
| `get_battery_status` | Battery level and recommendation |
| `get_low_battery_alerts` | Clinic-wide battery sweep |
| `get_device_usage` | Daily wear hours and compliance |
| `schedule_maintenance` | Book a clinic appointment |
| `create_support_ticket` | Log a patient issue |
| `get_upcoming_appointments` | Clinic schedule |
| `get_connectivity_issues` | Bluetooth fault sweep |
| `get_maintenance_due` | Service overdue sweep |

## Try these questions

```
Get me the full profile for patient P001
Which devices have battery below 20%?
Check daily usage compliance for device D007
Which devices have Bluetooth connectivity issues?
Which devices are overdue for maintenance?
Create a High priority Battery support ticket for patient P002
Book a maintenance appointment for P005 next Tuesday at 10:00 with Dr. Hansen, Main Clinic Room 3
```

---

## What this project shows

- **API design:** a documented REST API (Swagger) with Entity Framework Core and a seeded database
- **MCP tool design:** tools with clear names, descriptions and parameters so an AI model can use them reliably
- **Agentic AI with real actions:** the model reads data and also writes it (appointments, tickets)
- **Safe demo data:** a synthetic dataset, which matters in a healthcare-like domain
- **Testing and debugging across layers:** a test script for the Python-to-API link, and checks against Swagger for every answer
- **Deployment:** the .NET API runs in Docker on Render and is auto-deployed from GitHub on every push. It also serves the live demo page.

## Two ways to run it

| | Local (full version) | Online (Render) |
|---|---|---|
| What you get | Claude Desktop calls the 10 MCP tools | A web page with example questions (keyword rules, no AI model) |
| Needs | .NET 8 SDK, Python 3.12, Claude Desktop (Pro), Claude Code CLI | Only a browser. To deploy: a GitHub repo and a free Render account |
| Cost | Your Claude Pro plan | Free |
| Layers used | 1, 2, 3, 4 | 3 and 4 |

## Run locally with Claude Desktop

This is the full version of the project: Claude calls the 10 tools on your own PC.

**You need:** .NET 8 SDK, Python 3.12 (not 3.14), Claude Desktop with a Claude Pro plan, and the Claude Code CLI (`npm install -g @anthropic-ai/claude-code`).

**1. Start the API** (keep this terminal open)
```bash
cd HearingAssistant.API
dotnet run
```
Open http://localhost:5000/swagger to check it. The database is created and seeded on first run.

**2. Set up the Python MCP server** (second terminal)
```bash
cd hearing-mcp
py -3.12 -m venv venv
venv\Scripts\activate
pip install -r requirements.txt
python test_chat.py
```
`test_chat.py` should end with "All layers working!". The requirements pin `mcp<2`, because newer versions renamed `FastMCP`.

**3. Connect Claude** (use your own full paths)
```bash
claude auth login
claude mcp add --scope user hearing-assistant -- "C:\path\to\hearing-mcp\venv\Scripts\python.exe" "C:\path\to\hearing-mcp\server.py"
claude mcp list
```
`claude mcp list` should show `hearing-assistant` as **Connected**.

**4. Ask questions.** Open Claude Desktop, go to the **Code** tab (`</>`), and ask a question from the list above. The answer should show a `hearing-assistant` tool call. On the Microsoft Store version of Claude Desktop, the Chat tab did not load the server, so use the Code tab.

More detail, config paths and troubleshooting are in **[docs/SETUP.md](docs/SETUP.md)**.

## Deploy online (Render)

Only the .NET API is deployed. It also serves the live demo page, so one free host is enough.

**You need:** this repo on GitHub, a free Render account, and the `Dockerfile` in the repo root (already included).

1. Render -> **New** -> **Web Service** -> connect this GitHub repo.
2. Language **Docker**, branch `main`, Root Directory empty, instance type **Free ($0/month)**.
3. Add one environment variable: **Key** `Urls`, **Value** `http://0.0.0.0:10000`.
   `appsettings.json` uses `localhost:5000`, which only works inside the container. This variable makes the app listen on the port Render expects. Your local setup does not change.
4. Click **Deploy web service** and wait 5 to 10 minutes for **Live**.
5. Open `https://YOUR-SERVICE.onrender.com/` (demo page) and `/swagger` (API docs).

After this, every `git push` to `main` redeploys the same service automatically. The free server sleeps after about 15 minutes, so the first request can take up to a minute. The database is recreated and seeded on each deploy, so anything created through the API is lost. This is fine for a demo.

Full steps and problems I ran into are in **[docs/SETUP.md](docs/SETUP.md)**.

## Quick start

```bash
git clone https://github.com/varsha84/AI-Hearing-Device-Support-Assistant.git
cd AI-Hearing-Device-Support-Assistant/HearingAssistant.API
dotnet run
```

Open http://localhost:5000/swagger to see the API. The database is created and seeded on first run.

Then set up the MCP server and connect Claude. The full Windows setup, config paths, deployment steps and troubleshooting are in **[docs/SETUP.md](docs/SETUP.md)**.

## Tech stack

ASP.NET Web API (.NET 8) · Entity Framework Core 8 · SQLite · Python (FastMCP) · Model Context Protocol · Claude (Anthropic) · Swagger / OpenAPI · Docker · Render

## Project structure

```
HearingAssistant.API/    .NET 8 Web API (controllers, models, seeder)
  Controllers/           Devices, Patients, Tickets, Appointments, Ask (web demo)
  wwwroot/index.html     Live demo chat page
hearing-mcp/             Local Python MCP server (10 tools)
docs/SETUP.md            Full setup and troubleshooting
Dockerfile               Builds the API for Render
```

## License

MIT — free to use, modify, and share.