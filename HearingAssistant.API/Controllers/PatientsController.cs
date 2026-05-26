using HearingAssistant.API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HearingAssistant.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class PatientsController : ControllerBase
{
    private readonly HearingAssistantDbContext _db;
    public PatientsController(HearingAssistantDbContext db) => _db = db;

    /// <summary>Get all active patients with device summary</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Patients
            .Where(p => p.IsActive)
            .Include(p => p.Devices)
            .OrderBy(p => p.LastName)
            .Select(p => new {
                p.PatientCode, p.FullName, p.Age, p.Gender,
                p.Diagnosis, p.HearingLossType, p.HearingLossGrade,
                p.Audiologist, p.City, p.Country, p.RegisteredDate,
                DeviceCount = p.Devices.Count,
                Devices = p.Devices.Select(d => new {
                    d.DeviceCode, d.Brand, d.Model, d.Side, d.Status, d.BatteryLevel
                })
            }).ToListAsync();
        return Ok(new { Total = list.Count, Patients = list });
    }

    /// <summary>Get single patient by code e.g. P001</summary>
    [HttpGet("{code}")]
    public async Task<IActionResult> GetByCode(string code)
    {
        var p = await _db.Patients
            .Include(p => p.Devices)
            .Include(p => p.Appointments.Where(a => a.Status == "Scheduled"))
            .Include(p => p.SupportTickets.Where(t => t.Status == "Open"))
            .FirstOrDefaultAsync(p =>
                p.PatientCode == code.ToUpper() || p.Id.ToString() == code);

        if (p is null) return NotFound(new { message = $"Patient '{code}' not found." });

        return Ok(new {
            p.PatientCode, p.FullName, p.Age, p.Gender,
            p.Email, p.Phone, p.Diagnosis,
            p.HearingLossType, p.HearingLossGrade,
            p.Audiologist, p.City, p.Country, p.RegisteredDate,
            Devices = p.Devices.Select(d => new {
                d.DeviceCode, d.Brand, d.Model, d.DeviceType,
                d.Side, d.Status, d.BatteryLevel,
                d.ConnectivityStatus, d.DailyUsageHours,
                d.FirmwareVersion, d.WarrantyExpiry
            }),
            UpcomingAppointments = p.Appointments.Count,
            OpenSupportTickets   = p.SupportTickets.Count
        });
    }
}
