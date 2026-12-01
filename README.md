# AI Hearing Device Support Assistant

**Ask questions about hearing-aid patients and devices in plain English. Claude calls real tools, reads a live database, and takes actions such as booking appointments and creating support tickets.**

Built with the **Model Context Protocol (MCP)**, a **.NET 8 Web API**, **Entity Framework Core** and **SQLite**.
All patient data is **synthetic**. No real patient data is used.

---

## The problem

Clinic staff normally click through several screens to find a patient, check a device's battery, see who is overdue for service, or book a follow-up.
This project lets an audiologist simply type the question. Claude picks the right tool, queries the live clinic data, and answers.

## Example

> **You:** Which devices have battery below 15%?
>
> **Claude** (calls `get_low_battery_alerts` on the MCP server):

| Device | Model | Side | Battery | Patient | Audiologist |
|---|---|---|---|---|---|
| D032 | Signia Pure Charge&Go AX 7 | Right | 13% | Anders Karlsson (P018) | Dr. Priya Nair |
| D023 | Oticon More 1 miniRITE R | Left | 14% | Oskar Gustafsson (P014) | Dr. Michael Bauer |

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
Which devices have battery below 15%?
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
- **Deployment:** a Dockerfile for the API (Render) and an HTTP version of the MCP server (Vercel)

## Quick start

```bash
git clone https://github.com/varsha84/AI-Hearing-Device-Support-Assistant.git
cd AI-Hearing-Device-Support-Assistant/HearingAssistant.API
dotnet run
```

Open http://localhost:5000/swagger to see the API. The database is created and seeded on first run.

Then set up the MCP server and connect Claude. The full Windows setup, config paths, deployment steps and troubleshooting are in **[docs/SETUP.md](docs/SETUP.md)**.

## Tech stack

ASP.NET Web API (.NET 8) · Entity Framework Core 8 · SQLite · Python (FastMCP) · Model Context Protocol · Claude (Anthropic) · Swagger / OpenAPI · Docker · Render · Vercel

## Project structure

```
HearingAssistant.API/    .NET 8 Web API (controllers, models, seeder)
hearing-mcp/             Local Python MCP server (10 tools)
vercel-mcp/              The same tools over HTTP, for Vercel
docs/SETUP.md            Full setup and troubleshooting
Dockerfile               Builds the API for Render
```

## License

MIT

---

## License

MIT — free to use, modify, and share.
