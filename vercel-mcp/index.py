"""
Hearing Assistant MCP server for Vercel.
Same 10 tools as the local server.py, but it runs over HTTP.
It calls the .NET API at the address in the HEARING_API_URL setting.
"""
import os
import requests
from typing import Optional
from mcp.server.fastmcp import FastMCP

# Where the .NET API lives, for example https://hearing-api.onrender.com/api
API_URL = os.getenv("HEARING_API_URL", "http://localhost:5000/api")

# stateless_http + json_response = works on serverless (no memory between calls)
mcp = FastMCP(
    "AI Hearing Device Support Assistant",
    stateless_http=True,
    json_response=True,
)


def get(path, params=None):
    r = requests.get(API_URL + path, params=params, timeout=30)
    r.raise_for_status()
    return r.json()


def post(path, body):
    r = requests.post(API_URL + path, json=body, timeout=30)
    r.raise_for_status()
    return r.json()


@mcp.tool()
def get_patient(patient_code: str) -> dict:
    """Full profile for a patient, e.g. 'P001'."""
    return get(f"/patients/{patient_code}")


@mcp.tool()
def get_device_status(device_code: str) -> dict:
    """Health, firmware and alerts for a device, e.g. 'D001'."""
    return get(f"/devices/{device_code}")


@mcp.tool()
def get_battery_status(device_code: str) -> dict:
    """Battery level and recommendation for a device."""
    return get(f"/devices/{device_code}/battery")


@mcp.tool()
def get_low_battery_alerts(threshold: int = 30) -> dict:
    """Devices with battery below the threshold (default 30)."""
    return get("/devices/alerts/low-battery", {"threshold": threshold})


@mcp.tool()
def get_device_usage(device_code: str) -> dict:
    """Daily wear hours and compliance for a device."""
    return get(f"/devices/{device_code}/usage")


@mcp.tool()
def schedule_maintenance(patient_code: str, scheduled_at: str,
                         audiologist: str, location: str,
                         notes: str = "") -> dict:
    """Book a maintenance appointment. scheduled_at like 2026-12-08T10:00:00."""
    return post("/appointments", {
        "patientCode": patient_code,
        "appointmentType": "Maintenance",
        "scheduledAt": scheduled_at,
        "audiologist": audiologist,
        "location": location,
        "notes": notes,
    })


@mcp.tool()
def create_support_ticket(patient_code: str, issue_type: str,
                          description: str, priority: str = "Normal",
                          device_code: Optional[str] = None) -> dict:
    """Open a support ticket for a patient issue."""
    return post("/tickets/support", {
        "patientCode": patient_code,
        "deviceCode": device_code,
        "issueType": issue_type,
        "description": description,
        "priority": priority,
    })


@mcp.tool()
def get_upcoming_appointments(days: int = 30) -> dict:
    """Appointments in the next N days."""
    return get("/appointments/upcoming", {"days": days})


@mcp.tool()
def get_connectivity_issues() -> dict:
    """Devices with Bluetooth or wireless problems."""
    return get("/devices/alerts/connectivity")


@mcp.tool()
def get_maintenance_due() -> dict:
    """Devices overdue for service or due within 30 days."""
    return get("/devices/alerts/maintenance-due")


# Vercel looks for a variable called "app"
app = mcp.streamable_http_app()
