"""
Public demo: a chat box where anyone can ask about the clinic data.
This is the Vercel function behind the page. It does 3 things:
1. Gets the question from the page.
2. Asks Claude, and lets Claude use the read-only tools (they call the .NET API).
3. Sends the answer back to the page.
"""
from http.server import BaseHTTPRequestHandler
import json
import os
import requests
import anthropic

# Settings (set these in Vercel -> Settings -> Environment Variables)
API_URL = os.getenv("HEARING_API_URL", "http://localhost:5000/api")
MODEL = os.getenv("CLAUDE_MODEL", "claude-haiku-5-5")

SYSTEM = (
    "You are the AI Hearing Device Support Assistant for a hearing clinic demo. "
    "Always use the tools to get real data, never guess. Be concise and clinical. "
    "All data is synthetic. This public demo is read-only: if someone asks you to "
    "book an appointment or create a ticket, explain that writing is switched off here."
)

# Only READ tools are offered here, so strangers cannot change the data.
TOOLS = [
    {"name": "get_patient", "description": "Full profile for a patient, e.g. P001.",
     "input_schema": {"type": "object", "properties": {"patient_code": {"type": "string"}}, "required": ["patient_code"]}},
    {"name": "get_device_status", "description": "Health, firmware and alerts for a device, e.g. D001.",
     "input_schema": {"type": "object", "properties": {"device_code": {"type": "string"}}, "required": ["device_code"]}},
    {"name": "get_battery_status", "description": "Battery level and recommendation for a device.",
     "input_schema": {"type": "object", "properties": {"device_code": {"type": "string"}}, "required": ["device_code"]}},
    {"name": "get_low_battery_alerts", "description": "Devices with battery below a threshold (default 30).",
     "input_schema": {"type": "object", "properties": {"threshold": {"type": "integer"}}, "required": []}},
    {"name": "get_device_usage", "description": "Daily wear hours and compliance for a device.",
     "input_schema": {"type": "object", "properties": {"device_code": {"type": "string"}}, "required": ["device_code"]}},
    {"name": "get_upcoming_appointments", "description": "Appointments in the next N days (default 30).",
     "input_schema": {"type": "object", "properties": {"days": {"type": "integer"}}, "required": []}},
    {"name": "get_connectivity_issues", "description": "Devices with Bluetooth or wireless problems.",
     "input_schema": {"type": "object", "properties": {}, "required": []}},
    {"name": "get_maintenance_due", "description": "Devices overdue for service or due within 30 days.",
     "input_schema": {"type": "object", "properties": {}, "required": []}},
]


def call_api(name, args):
    """Turn a tool name into a request to the .NET API and return the JSON."""
    path = {
        "get_patient": "/patients/" + str(args.get("patient_code", "")),
        "get_device_status": "/devices/" + str(args.get("device_code", "")),
        "get_battery_status": "/devices/" + str(args.get("device_code", "")) + "/battery",
        "get_low_battery_alerts": "/devices/alerts/low-battery",
        "get_device_usage": "/devices/" + str(args.get("device_code", "")) + "/usage",
        "get_upcoming_appointments": "/appointments/upcoming",
        "get_connectivity_issues": "/devices/alerts/connectivity",
        "get_maintenance_due": "/devices/alerts/maintenance-due",
    }[name]
    params = {}
    if name == "get_low_battery_alerts":
        params["threshold"] = args.get("threshold", 30)
    if name == "get_upcoming_appointments":
        params["days"] = args.get("days", 30)
    r = requests.get(API_URL + path, params=params, timeout=50)
    r.raise_for_status()
    return r.json()


def run_chat(client, messages):
    """Ask Claude. If Claude wants a tool, run it and ask again. Stop after 6 rounds."""
    used_tools = []
    for _ in range(6):
        response = client.messages.create(
            model=MODEL,
            max_tokens=900,
            system=SYSTEM,
            tools=TOOLS,
            messages=messages,
        )
        if response.stop_reason != "tool_use":
            text = "".join(b.text for b in response.content if b.type == "text")
            return text, used_tools

        results = []
        for block in response.content:
            if block.type == "tool_use":
                used_tools.append(block.name)
                try:
                    result = json.dumps(call_api(block.name, block.input))
                except Exception as e:
                    result = json.dumps({"error": str(e)})
                results.append({"type": "tool_result", "tool_use_id": block.id, "content": result})
        messages.append({"role": "assistant", "content": response.content})
        messages.append({"role": "user", "content": results})
    return "Sorry, that took too many steps. Please try a simpler question.", used_tools


def make_client():
    return anthropic.Anthropic()  # reads ANTHROPIC_API_KEY from the environment


class handler(BaseHTTPRequestHandler):
    def send_json(self, code, data):
        body = json.dumps(data).encode()
        self.send_response(code)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        """The page calls this when it loads, to wake up the free Render API."""
        try:
            requests.get(API_URL + "/patients/P001", timeout=55)
            self.send_json(200, {"ok": True})
        except Exception as e:
            self.send_json(200, {"ok": False, "error": str(e)})

    def do_POST(self):
        try:
            size = int(self.headers.get("Content-Length", 0))
            data = json.loads(self.rfile.read(size))
            # Keep only the last 6 turns, as plain text, and limit the length
            messages = []
            for m in data.get("messages", [])[-6:]:
                if m.get("role") in ("user", "assistant") and isinstance(m.get("content"), str):
                    messages.append({"role": m["role"], "content": m["content"][:1000]})
            if not messages or messages[-1]["role"] != "user":
                self.send_json(400, {"error": "Please send a question."})
                return
            answer, used_tools = run_chat(make_client(), messages)
            self.send_json(200, {"answer": answer, "tools": used_tools})
        except Exception as e:
            self.send_json(500, {"error": "Something went wrong: " + str(e)})
