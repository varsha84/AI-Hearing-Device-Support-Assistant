using HearingAssistant.API.Data;
using HearingAssistant.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HearingAssistant.API.Controllers;

// ═══════════════════════════════════════════
//  APPOINTMENTS
// ═══════════════════════════════════════════
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AppointmentsController : ControllerBase
{
    private readonly HearingAssistantDbContext _db;
    public AppointmentsController(HearingAssistantDbContext db) => _db = db;

    /// <summary>Upcoming appointments within N days (default 30)</summary>
    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming([FromQuery] int days = 30)
    {
        var cutoff = DateTime.Today.AddDays(days);
        var list = await _db.Appointments.Include(a => a.Patient)
            .Where(a => a.Status == "Scheduled" && a.ScheduledAt >= DateTime.Today && a.ScheduledAt <= cutoff)
            .OrderBy(a => a.ScheduledAt)
            .Select(a => new {
                a.Id, a.AppointmentType, a.ScheduledAt,
                a.Audiologist, a.Status, a.Location, a.Notes,
                Patient = new { a.Patient.PatientCode, a.Patient.FullName, a.Patient.Phone }
            }).ToListAsync();
        return Ok(new { TotalUpcoming = list.Count, DaysAhead = days, Appointments = list });
    }

    /// <summary>Schedule a new maintenance appointment</summary>
    [HttpPost]
    public async Task<IActionResult> Schedule([FromBody] ScheduleRequest req)
    {
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.PatientCode == req.PatientCode.ToUpper());
        if (patient is null) return NotFound(new { message = $"Patient '{req.PatientCode}' not found." });

        var appt = new Appointment {
            PatientId = patient.Id, AppointmentType = req.AppointmentType,
            ScheduledAt = req.ScheduledAt, Audiologist = req.Audiologist,
            Status = "Scheduled", Location = req.Location, Notes = req.Notes, CreatedAt = DateTime.Now
        };
        _db.Appointments.Add(appt);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Appointment scheduled successfully.", appt.Id, appt.AppointmentType, appt.ScheduledAt, appt.Audiologist, appt.Location, Patient = patient.FullName });
    }
}

public record ScheduleRequest(string PatientCode, string AppointmentType, DateTime ScheduledAt, string Audiologist, string Location, string Notes);

// ═══════════════════════════════════════════
//  SUPPORT TICKETS
// ═══════════════════════════════════════════
[ApiController]
[Route("api/tickets/support")]
[Produces("application/json")]
public class SupportTicketsController : ControllerBase
{
    private readonly HearingAssistantDbContext _db;
    public SupportTicketsController(HearingAssistantDbContext db) => _db = db;

    /// <summary>List support tickets — filter by status</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status = null)
    {
        var q = _db.SupportTickets.Include(t => t.Patient).Include(t => t.Device).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(t => t.Status == status);

        var list = await q.OrderByDescending(t => t.CreatedAt)
            .Select(t => new {
                t.TicketNumber, t.IssueType, t.Description, t.Priority, t.Status, t.CreatedAt, t.AssignedTo,
                Patient = new { t.Patient.PatientCode, t.Patient.FullName },
                Device  = t.Device == null ? null : new { t.Device!.DeviceCode, t.Device.Model }
            }).ToListAsync();
        return Ok(new { Total = list.Count, Tickets = list });
    }

    /// <summary>Create a support ticket for a patient device issue</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSupportTicketRequest req)
    {
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.PatientCode == req.PatientCode.ToUpper());
        if (patient is null) return NotFound(new { message = $"Patient '{req.PatientCode}' not found." });

        Device? device = null;
        if (!string.IsNullOrWhiteSpace(req.DeviceCode))
            device = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceCode == req.DeviceCode.ToUpper());

        var count  = await _db.SupportTickets.CountAsync();
        var ticket = new SupportTicket {
            TicketNumber = $"TKT-{1001+count}", PatientId = patient.Id, DeviceId = device?.Id,
            IssueType = req.IssueType, Description = req.Description,
            Priority = req.Priority, Status = "Open", CreatedAt = DateTime.Now, AssignedTo = "Support Team"
        };
        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Support ticket created successfully.", ticket.TicketNumber, ticket.Priority, ticket.Status, ticket.AssignedTo, Patient = patient.FullName, Device = device?.Model });
    }
}

public record CreateSupportTicketRequest(string PatientCode, string? DeviceCode, string IssueType, string Description, string Priority);

// ═══════════════════════════════════════════
//  SERVICE TICKETS
// ═══════════════════════════════════════════
[ApiController]
[Route("api/tickets/service")]
[Produces("application/json")]
public class ServiceTicketsController : ControllerBase
{
    private readonly HearingAssistantDbContext _db;
    public ServiceTicketsController(HearingAssistantDbContext db) => _db = db;

    /// <summary>Create a service/maintenance ticket for a device</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateServiceTicketRequest req)
    {
        var device = await _db.Devices.Include(d => d.Patient)
            .FirstOrDefaultAsync(d => d.DeviceCode == req.DeviceCode.ToUpper());
        if (device is null) return NotFound(new { message = $"Device '{req.DeviceCode}' not found." });

        var count  = await _db.ServiceTickets.CountAsync();
        var ticket = new ServiceTicket {
            TicketNumber = $"SVC-{2001+count}", DeviceId = device.Id,
            ServiceType = req.ServiceType, Description = req.Description,
            Priority = req.Priority, Status = "Open", CreatedAt = DateTime.Now
        };
        _db.ServiceTickets.Add(ticket);
        device.Status = "Service Scheduled";
        await _db.SaveChangesAsync();
        return Ok(new { message = "Service ticket created. Device status updated to 'Service Scheduled'.", ticket.TicketNumber, ticket.ServiceType, ticket.Priority, Device = new { device.DeviceCode, device.Model, device.Side }, Patient = device.Patient.FullName });
    }

    /// <summary>Get all open service tickets</summary>
    [HttpGet("open")]
    public async Task<IActionResult> GetOpen()
    {
        var list = await _db.ServiceTickets.Include(t => t.Device).ThenInclude(d => d.Patient)
            .Where(t => t.Status == "Open").OrderBy(t => t.Priority)
            .Select(t => new {
                t.TicketNumber, t.ServiceType, t.Description, t.Priority, t.Status, t.CreatedAt,
                Device  = new { t.Device.DeviceCode, t.Device.Model, t.Device.Side },
                Patient = new { t.Device.Patient.PatientCode, t.Device.Patient.FullName }
            }).ToListAsync();
        return Ok(new { Total = list.Count, Tickets = list });
    }
}

public record CreateServiceTicketRequest(string DeviceCode, string ServiceType, string Description, string Priority);
