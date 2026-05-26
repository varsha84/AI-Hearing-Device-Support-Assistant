"""
api_client.py — AI Hearing Device Support Assistant
----------------------------------------------------
HTTP wrapper around the HearingAssistant .NET Web API.
All MCP tools call these functions — never the API directly.
Base URL is configurable via HEARING_ASSISTANT_API_URL env variable.
"""

import os
import requests
from typing import Optional

BASE_URL = os.getenv("HEARING_ASSISTANT_API_URL", "http://localhost:5000/api")
TIMEOUT  = 10

def _get(path: str, params: dict = {}) -> dict | list:
    r = requests.get(f"{BASE_URL}{path}", params=params, timeout=TIMEOUT)
    r.raise_for_status()
    return r.json()

def _post(path: str, body: dict) -> dict:
    r = requests.post(f"{BASE_URL}{path}", json=body, timeout=TIMEOUT)
    r.raise_for_status()
    return r.json()

# Patients
def get_all_patients() -> dict:           return _get("/patients")
def get_patient(code: str) -> dict:       return _get(f"/patients/{code}")

# Devices
def get_device_status(code: str) -> dict: return _get(f"/devices/{code}")
def get_battery_status(code: str) -> dict:return _get(f"/devices/{code}/battery")
def get_device_usage(code: str) -> dict:  return _get(f"/devices/{code}/usage")
def get_low_battery_alerts(threshold: int = 30) -> dict:
    return _get("/devices/alerts/low-battery", {"threshold": threshold})
def get_connectivity_issues() -> dict:    return _get("/devices/alerts/connectivity")
def get_maintenance_due() -> dict:        return _get("/devices/alerts/maintenance-due")

# Appointments
def get_upcoming_appointments(days: int = 30) -> dict:
    return _get("/appointments/upcoming", {"days": days})

def schedule_maintenance(patient_code: str, scheduled_at: str,
                         audiologist: str, location: str, notes: str = "") -> dict:
    return _post("/appointments", {
        "patientCode": patient_code, "appointmentType": "Maintenance",
        "scheduledAt": scheduled_at, "audiologist": audiologist,
        "location": location, "notes": notes
    })

# Tickets
def create_support_ticket(patient_code: str, issue_type: str,
                          description: str, priority: str,
                          device_code: Optional[str] = None) -> dict:
    return _post("/tickets/support", {
        "patientCode": patient_code, "deviceCode": device_code,
        "issueType": issue_type, "description": description, "priority": priority
    })

def create_service_ticket(device_code: str, service_type: str,
                          description: str, priority: str) -> dict:
    return _post("/tickets/service", {
        "deviceCode": device_code, "serviceType": service_type,
        "description": description, "priority": priority
    })

def get_open_service_tickets() -> dict:
    return _get("/tickets/service/open")

def get_open_support_tickets(status: str = "Open") -> dict:
    return _get("/tickets/support", {"status": status})
