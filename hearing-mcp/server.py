"""
AI Hearing Device Support Assistant — MCP Server
=================================================
Connects Claude Desktop to the HearingAssistant .NET Web API via the
Model Context Protocol, giving audiologists and clinic staff instant
access to live patient and device data through plain English.

10 Clinical Tools
-----------------
 1.  get_patient()               — full patient profile
 2.  get_device_status()         — device health + active alerts
 3.  get_battery_status()        — battery level + recommendation
 4.  get_low_battery_alerts()    — clinic-wide battery sweep
 5.  get_device_usage()          — daily wear hours + compliance score
 6.  schedule_maintenance()      — book a clinic appointment
 7.  create_support_ticket()     — log a patient issue
 8.  get_upcoming_appointments() — clinic schedule overview
 9.  get_connectivity_issues()   — Bluetooth fault sweep
10.  get_maintenance_due()       — service overdue sweep

Architecture
------------
Claude Desktop
  | MCP Protocol
  v
MCP Server (this file)
  | HTTP REST
  v
HearingAssistant.API (.NET 8 + EF Core)
  | EF Core
  v
hearing-assistant.db (SQLite — 25 patients, 40+ devices)
"""

from mcp.server.fastmcp import FastMCP
from typing import Optional
import api_client as api

mcp = FastMCP("AI Hearing Device Support Assistant")


@mcp.tool()
def get_patient(patient_code: str) -> dict:
    """
    Retrieve the full profile for a patient — personal details, diagnosis,
    hearing loss type and grade, assigned audiologist, device summary,
    open support tickets, and upcoming appointments.

    Args:
        patient_code: Patient identifier e.g. 'P001' or 'P014'
    """
    try:
        return api.get_patient(patient_code)
    except Exception as e:
        return {"error": str(e), "tool": "get_patient", "input": patient_code}


@mcp.tool()
def get_device_status(device_code: str) -> dict:
    """
    Check whether a hearing device is active, faulty, or scheduled for service.
    Returns firmware version, battery, connectivity, program settings,
    service dates, warranty status, and a list of any active alerts.

    Args:
        device_code: Device identifier e.g. 'D001' or 'D023'
    """
    try:
        return api.get_device_status(device_code)
    except Exception as e:
        return {"error": str(e), "tool": "get_device_status", "input": device_code}


@mcp.tool()
def get_battery_status(device_code: str) -> dict:
    """
    Get the battery health and charge level for a specific hearing device.
    Returns battery percentage, status label (Good/Moderate/Low/Critical),
    battery type (Rechargeable/Disposable), and a care recommendation.

    Args:
        device_code: Device identifier e.g. 'D005'
    """
    try:
        return api.get_battery_status(device_code)
    except Exception as e:
        return {"error": str(e), "tool": "get_battery_status", "input": device_code}


@mcp.tool()
def get_low_battery_alerts(threshold: int = 30) -> dict:
    """
    Scan all active hearing devices and return those below the battery threshold.
    Includes patient name and phone number so clinic staff can proactively
    contact patients. Sorted from lowest to highest battery level.
    Useful for morning clinic reviews and shift handovers.

    Args:
        threshold: Flag devices below this battery percentage. Default 30.
                   Use 15 to show only critical devices.
    """
    try:
        return api.get_low_battery_alerts(threshold)
    except Exception as e:
        return {"error": str(e), "tool": "get_low_battery_alerts"}


@mcp.tool()
def get_device_usage(device_code: str) -> dict:
    """
    View daily usage statistics and wearing compliance for a hearing device.
    Returns average daily hours, weekly usage days, estimated weekly total,
    compliance percentage against the 10-hour clinical recommendation,
    a compliance status (Good/Moderate/Poor), and a plain-English
    recommendation for the audiologist.

    Args:
        device_code: Device identifier e.g. 'D007'
    """
    try:
        return api.get_device_usage(device_code)
    except Exception as e:
        return {"error": str(e), "tool": "get_device_usage", "input": device_code}


@mcp.tool()
def schedule_maintenance(
    patient_code: str,
    scheduled_at: str,
    audiologist: str,
    location: str,
    notes: str = ""
) -> dict:
    """
    Book a clinic maintenance or servicing appointment for a patient.
    Saves the appointment to the database and returns confirmation details.

    Args:
        patient_code:  Patient identifier e.g. 'P005'
        scheduled_at:  ISO 8601 date-time e.g. '2025-07-15T10:00:00'
        audiologist:   Full name of the assigned audiologist
        location:      Clinic room or branch e.g. 'Main Clinic - Room 3'
        notes:         Optional notes about the reason for the appointment
    """
    try:
        return api.schedule_maintenance(
            patient_code, scheduled_at, audiologist, location, notes)
    except Exception as e:
        return {"error": str(e), "tool": "schedule_maintenance"}


@mcp.tool()
def create_support_ticket(
    patient_code: str,
    issue_type: str,
    description: str,
    priority: str = "Normal",
    device_code: Optional[str] = None
) -> dict:
    """
    Open a support ticket to log a patient-reported device issue or complaint.
    The ticket is assigned to the support team and tracked in the system.

    Args:
        patient_code:  Patient identifier e.g. 'P008'
        issue_type:    Category — 'Battery', 'Connectivity', 'Audio',
                       'Physical', 'Firmware', or 'Other'
        description:   Clear description of what the patient reported
        priority:      'Low', 'Normal', 'High', or 'Critical'
        device_code:   Optional — link ticket to a device e.g. 'D012'
    """
    try:
        return api.create_support_ticket(
            patient_code, issue_type, description, priority, device_code)
    except Exception as e:
        return {"error": str(e), "tool": "create_support_ticket"}


@mcp.tool()
def get_upcoming_appointments(days: int = 30) -> dict:
    """
    List all scheduled clinic appointments coming up within the next N days.
    Returns appointment type, date/time, audiologist, location, and patient
    contact details. Useful for daily or weekly clinic planning.

    Args:
        days: How many days ahead to look. Default 30, recommended max 90.
    """
    try:
        return api.get_upcoming_appointments(days)
    except Exception as e:
        return {"error": str(e), "tool": "get_upcoming_appointments"}


@mcp.tool()
def get_connectivity_issues() -> dict:
    """
    Find all hearing devices currently experiencing Bluetooth or wireless
    connectivity problems. Returns device details, connectivity status,
    hours since last successful sync, and patient contact details so
    the support team can follow up promptly.
    """
    try:
        return api.get_connectivity_issues()
    except Exception as e:
        return {"error": str(e), "tool": "get_connectivity_issues"}


@mcp.tool()
def get_maintenance_due() -> dict:
    """
    Retrieve all hearing devices that are overdue for their scheduled service
    or have a maintenance appointment due within the next 30 days.
    Includes days until due (negative = already overdue), device details,
    and the assigned audiologist for scheduling coordination.
    """
    try:
        return api.get_maintenance_due()
    except Exception as e:
        return {"error": str(e), "tool": "get_maintenance_due"}


if __name__ == "__main__":
    mcp.run()
