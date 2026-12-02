# My Learning Notes: AI Hearing Device Support Assistant

Short notes in my own words, so I can explain every part of this project.

---

## The big idea in one sentence

I gave Claude a "phone" to call my existing .NET API, so a person can ask questions in plain English instead of clicking through screens.

## The restaurant analogy

| Restaurant | My project |
|---|---|
| Customer orders in plain words | The audiologist types a question |
| Waiter who knows the menu | Claude (Layer 1) and the MCP server (Layer 2) |
| Kitchen that does the real work | The .NET API (Layer 3) |
| Pantry with the ingredients | The SQLite database (Layer 4) |

The customer never goes into the kitchen. Claude never touches the database. It can only use the 10 tools on the menu.

---

## The 4 layers in simple words

**Layer 1: Claude (the AI client)**
- Reads my question and decides which tool to use.
- It knows the tools because the MCP server tells it their names and descriptions.
- It only sees the results the tools send back, never the database.

**Layer 2: the Python MCP server (`hearing-mcp/server.py`)**
- Each tool is a Python function marked with `@mcp.tool()`.
- The docstring under the function is what Claude reads to understand the tool.
- Inside, the function calls `api_client.py`, which makes a normal HTTP request to the .NET API.
- Claude starts this program itself in the background. I do not run `server.py` by hand.

**Layer 3: the .NET Web API (`HearingAssistant.API/`)**
- The real logic lives here: finding a patient, working out battery status, checking wear-time compliance, finding devices overdue for service, creating appointments and tickets.
- I can test it myself in Swagger at `http://localhost:5000/swagger`.
- Nothing in it knows about AI.

**Layer 4: the SQLite database (`hearing-assistant.db`)**
- One file with the tables: patients, devices, appointments, support tickets, service tickets, maintenance records.
- Entity Framework Core creates it on first run, and the seeder fills it with 25 fake patients and 40+ devices.
- It is not stored in Git, so everyone gets a fresh copy.

---

## One question, all the way through

Question: "Which devices have battery below 15%?"

1. Claude chooses `get_low_battery_alerts` with `threshold = 15`.
2. The MCP server calls `GET /api/devices/alerts/low-battery?threshold=15`.
3. The API asks Entity Framework for active devices below 15%.
4. SQLite returns the rows.
5. The rows go back up as JSON, and Claude writes the answer as a table.

How I check it: I call the same endpoint in Swagger and compare. The numbers must match.

---

## Words I should be able to explain

- **MCP (Model Context Protocol):** a standard way to give an AI model a list of tools it can call.
- **Tool:** a function that Claude can call, with a name, a description and parameters.
- **stdio:** how Claude talks to my local MCP server, through standard input and output. Claude starts the program and sends it messages.
- **REST API:** a web address that returns data (JSON) when you call it.
- **Entity Framework Core:** a library that lets C# code talk to the database without writing SQL by hand.
- **Seeder:** code that fills an empty database with starting data.
- **Swagger:** a web page that lists every API endpoint and lets me try them.
- **Synthetic data:** made-up data. It means no real patient is ever involved.

---

## What went wrong on the new PC, and what I learned

| Problem | Cause | Fix |
|---|---|---|
| `dotnet run` could not start | I had .NET SDK 9 only, and the project targets .NET 8 | Install the .NET 8 SDK next to it |
| `ModuleNotFoundError: mcp.server.fastmcp` | `pip` installed mcp 2.x, which renamed `FastMCP` | Pin `mcp[cli]<2` in `requirements.txt` |
| `claude mcp list` said "Failed to connect" | The server crashed on start (the error above) | Run `server.py` by hand to read the real error |
| Claude Desktop chat did not show my tools | The Microsoft Store version keeps its config in a different folder, and the Chat tab did not load the server | Use `claude mcp add` and the Code tab |
| Claude answered with old numbers | That chat did not have my server loaded, so it used an old conversation | Check that the answer shows a `hearing-assistant` tool call |

The main lesson: when a layer fails, test it on its own. First Swagger (Layer 3), then `test_chat.py` (Layer 2 to 3), then `claude mcp list` (Layer 1 to 2).

---

## Deployment in my own words

- Vercel cannot run .NET, so the API goes to Render using the Dockerfile.
- Render needs the app to listen on `0.0.0.0:10000`. My `appsettings.json` said `localhost:5000`, so I added the environment variable `Urls` = `http://0.0.0.0:10000` on Render. Locally nothing changes.
- A live Claude chat on the web needs a paid Anthropic API key (separate from Claude Pro). I chose a free option instead: a small `POST /api/ask` endpoint with keyword rules, plus a chat page in `wwwroot`. It is not real AI, so I say that clearly in the README. The real AI version runs locally with Claude Desktop and MCP.
- Render auto-deploys on every `git push`, so the same service updates itself.
- Render's free tier sleeps when idle, so the first call can take up to a minute.
- The public page has no login, so only synthetic data should sit behind it.

---

## 30-second answer for an interview

"I built an AI assistant for a hearing-clinic scenario. A .NET 8 API with Entity Framework and SQLite holds the patient and device data. A Python MCP server exposes ten tools on top of that API, so Claude can answer questions like which devices have low battery, and can also book appointments and create tickets. I tested each layer separately, checked answers against Swagger, and used synthetic data only."

## Questions I should be ready for

1. Why MCP instead of putting the logic inside the prompt?
2. How does Claude know which tool to call? (The tool names, descriptions and parameters.)
3. What stops Claude from doing something dangerous? (It can only call the 10 tools, and the API decides what each tool can do.)
4. How would I secure the hosted version? (An API key or OAuth on the MCP endpoint, and a real database.)
5. How did I test it? (Swagger, `test_chat.py`, one-shot `claude -p` runs, and comparing results.)
6. What would I improve next? (Authentication, a persistent database, automated tests, and an audit log of tool calls.)
