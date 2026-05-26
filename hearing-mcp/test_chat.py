"""
test_chat.py — AI Hearing Device Support Assistant
===================================================
Test all layers WITHOUT Claude Desktop.
Run this first to confirm Layer 2 -> Layer 3 is working.

Usage:
    python test_chat.py              # quick layer test
    python test_chat.py --chat       # interactive AI chat (needs API key)

Requirements:
    .NET API must be running on http://localhost:5000
"""

import sys
import api_client as api

# ── Quick Layer Test ──────────────────────────────────────
def run_layer_test():
    print("=" * 55)
    print("  AI Hearing Device Support Assistant")
    print("  Layer 2 -> Layer 3 Connection Test")
    print("=" * 55)

    try:
        print("\n[Tool: get_patient — P001]")
        p = api.get_patient("P001")
        print(f"  Name       : {p.get('fullName')}")
        print(f"  Age        : {p.get('age')}")
        print(f"  Diagnosis  : {p.get('diagnosis')}")
        print(f"  Audiologist: {p.get('audiologist')}")

        print("\n[Tool: get_low_battery_alerts — threshold 30%]")
        b = api.get_low_battery_alerts(30)
        print(f"  Total alerts  : {b.get('totalAlerts')}")
        print(f"  Critical count: {b.get('criticalCount')}")
        for d in b.get('devices', [])[:3]:
            print(f"  {d['deviceCode']} — {d['patient']['fullName']} — {d['batteryLevel']}%")

        print("\n[Tool: get_connectivity_issues]")
        c = api.get_connectivity_issues()
        print(f"  Total issues: {c.get('totalIssues')}")

        print("\n[Tool: get_upcoming_appointments]")
        a = api.get_upcoming_appointments(30)
        print(f"  Upcoming: {a.get('totalUpcoming')} appointments")

        print("\n[Tool: get_maintenance_due]")
        m = api.get_maintenance_due()
        print(f"  Due/Overdue: {m.get('totalDue')} devices")

        print("\n" + "=" * 55)
        print("  All layers working!")
        print("  Layer 2 (Python MCP) -> Layer 3 (.NET API) OK")
        print("=" * 55)

    except Exception as e:
        print(f"\nERROR: {e}")
        print("\nMake sure the .NET API is running:")
        print("  VS 2022 -> HearingAssistant.API profile -> F5")
        print("  Then verify: http://localhost:5000/swagger")


# ── Interactive AI Chat (needs Anthropic API key) ─────────
def run_chat():
    try:
        import anthropic
    except ImportError:
        print("Install anthropic: pip install anthropic")
        return

    api_key = input("Enter your Anthropic API key (sk-ant-...): ").strip()
    if not api_key:
        print("No API key provided.")
        return

    client = anthropic.Anthropic(api_key=api_key)

    TOOLS = [
        {"name":"get_patient","description":"Get full profile for a patient.","input_schema":{"type":"object","properties":{"patient_code":{"type":"string"}},"required":["patient_code"]}},
        {"name":"get_device_status","description":"Check if a hearing device is active or faulty.","input_schema":{"type":"object","properties":{"device_code":{"type":"string"}},"required":["device_code"]}},
        {"name":"get_battery_status","description":"Get battery level and health for a device.","input_schema":{"type":"object","properties":{"device_code":{"type":"string"}},"required":["device_code"]}},
        {"name":"get_low_battery_alerts","description":"Scan all devices below battery threshold.","input_schema":{"type":"object","properties":{"threshold":{"type":"integer"}},"required":[]}},
        {"name":"get_device_usage","description":"Get daily usage hours and compliance score.","input_schema":{"type":"object","properties":{"device_code":{"type":"string"}},"required":["device_code"]}},
        {"name":"get_upcoming_appointments","description":"List upcoming clinic appointments.","input_schema":{"type":"object","properties":{"days":{"type":"integer"}},"required":[]}},
        {"name":"get_connectivity_issues","description":"Find devices with Bluetooth problems.","input_schema":{"type":"object","properties":{},"required":[]}},
        {"name":"get_maintenance_due","description":"Get devices overdue for service.","input_schema":{"type":"object","properties":{},"required":[]}},
        {"name":"create_support_ticket","description":"Create a support ticket for a patient issue.","input_schema":{"type":"object","properties":{"patient_code":{"type":"string"},"issue_type":{"type":"string"},"description":{"type":"string"},"priority":{"type":"string"},"device_code":{"type":"string"}},"required":["patient_code","issue_type","description","priority"]}},
        {"name":"schedule_maintenance","description":"Schedule a clinic maintenance appointment.","input_schema":{"type":"object","properties":{"patient_code":{"type":"string"},"scheduled_at":{"type":"string"},"audiologist":{"type":"string"},"location":{"type":"string"},"notes":{"type":"string"}},"required":["patient_code","scheduled_at","audiologist","location"]}},
    ]

    def run_tool(name, inputs):
        import json
        print(f"  [calling {name}]")
        try:
            fn_map = {
                "get_patient":               lambda: api.get_patient(inputs["patient_code"]),
                "get_device_status":         lambda: api.get_device_status(inputs["device_code"]),
                "get_battery_status":        lambda: api.get_battery_status(inputs["device_code"]),
                "get_low_battery_alerts":    lambda: api.get_low_battery_alerts(inputs.get("threshold",30)),
                "get_device_usage":          lambda: api.get_device_usage(inputs["device_code"]),
                "get_upcoming_appointments": lambda: api.get_upcoming_appointments(inputs.get("days",30)),
                "get_connectivity_issues":   lambda: api.get_connectivity_issues(),
                "get_maintenance_due":       lambda: api.get_maintenance_due(),
                "create_support_ticket":     lambda: api.create_support_ticket(inputs["patient_code"],inputs["issue_type"],inputs["description"],inputs["priority"],inputs.get("device_code")),
                "schedule_maintenance":      lambda: api.schedule_maintenance(inputs["patient_code"],inputs["scheduled_at"],inputs["audiologist"],inputs["location"],inputs.get("notes","")),
            }
            return json.dumps(fn_map[name]())
        except Exception as e:
            return json.dumps({"error": str(e)})

    messages = []
    print("\n" + "=" * 55)
    print("  AI Hearing Device Support Assistant — Chat")
    print("  Type your question. Type 'quit' to exit.")
    print("=" * 55)

    while True:
        user_input = input("\nYou: ").strip()
        if user_input.lower() in ("quit","exit","q"):
            print("Goodbye!")
            break
        if not user_input:
            continue

        messages.append({"role":"user","content":user_input})

        while True:
            response = client.messages.create(
                model="claude-sonnet-4-5", max_tokens=1024,
                system="You are the AI Hearing Device Support Assistant. Always use tools to get real data. Be concise and clinical.",
                tools=TOOLS, messages=messages
            )
            if response.stop_reason == "tool_use":
                results = []
                for block in response.content:
                    if block.type == "tool_use":
                        result = run_tool(block.name, block.input)
                        results.append({"type":"tool_result","tool_use_id":block.id,"content":result})
                messages.append({"role":"assistant","content":response.content})
                messages.append({"role":"user","content":results})
            else:
                answer = next((b.text for b in response.content if hasattr(b,"text")),"")
                print(f"\nAssistant: {answer}")
                messages.append({"role":"assistant","content":answer})
                break


if __name__ == "__main__":
    if "--chat" in sys.argv:
        run_chat()
    else:
        run_layer_test()
