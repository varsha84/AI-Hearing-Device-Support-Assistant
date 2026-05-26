using HearingAssistant.API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HearingAssistant.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class DevicesController : ControllerBase
{
    private readonly HearingAssistantDbContext _db;
    public DevicesController(HearingAssistantDbContext db) => _db = db;

    /// <summary>Full device status — active/faulty, firmware, all alerts</summary>
    [HttpGet("{code}")]
    public async Task<IActionResult> GetStatus(string code)
    {
        var d = await _db.Devices.Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.DeviceCode == code.ToUpper());
        if (d is null) return NotFound(new { message = $"Device '{code}' not found." });

        var alerts = BuildAlerts(d);
        return Ok(new {
            d.DeviceCode, d.Brand, d.Model, d.DeviceType,
            d.SerialNumber, d.Side, d.FirmwareVersion,
            d.Status, d.PurchaseDate, d.WarrantyExpiry,
            Battery = new { d.BatteryLevel, d.BatteryType, Status = BatteryLabel(d.BatteryLevel), NeedsCharging = d.BatteryLevel < 30 },
            Connectivity = new { d.ConnectivityStatus, d.HasConnectivityIssue, LastSync = d.LastSyncDate, HoursSinceSync = (int)(DateTime.Now - d.LastSyncDate).TotalHours },
            Settings = new { d.CurrentProgram, d.VolumeLevel, d.NoiseReduction },
            Service  = new { d.LastServiceDate, d.NextServiceDue, IsOverdue = d.NextServiceDue < DateTime.Today },
            Patient  = new { d.Patient.PatientCode, d.Patient.FullName },
            Alerts = alerts, AlertCount = alerts.Count
        });
    }

    /// <summary>Battery health and charge level</summary>
    [HttpGet("{code}/battery")]
    public async Task<IActionResult> GetBattery(string code)
    {
        var d = await _db.Devices.Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.DeviceCode == code.ToUpper());
        if (d is null) return NotFound(new { message = $"Device '{code}' not found." });

        return Ok(new {
            d.DeviceCode, d.Brand, d.Model, d.Side,
            PatientName = d.Patient.FullName,
            d.BatteryLevel, d.BatteryType,
            BatteryStatus  = BatteryLabel(d.BatteryLevel),
            IsCritical     = d.BatteryLevel < 15,
            NeedsCharging  = d.BatteryLevel < 30,
            Recommendation = d.BatteryLevel < 15
                ? "Charge immediately — device may shut down soon"
                : d.BatteryLevel < 30 ? "Charge before next use" : "Battery level is acceptable"
        });
    }

    /// <summary>Daily usage statistics and compliance score</summary>
    [HttpGet("{code}/usage")]
    public async Task<IActionResult> GetUsage(string code)
    {
        var d = await _db.Devices.Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.DeviceCode == code.ToUpper());
        if (d is null) return NotFound(new { message = $"Device '{code}' not found." });

        const double recommended = 10.0;
        int pct    = Math.Min((int)(d.DailyUsageHours / recommended * 100), 100);
        string status = pct >= 80 ? "Good" : pct >= 50 ? "Moderate" : "Poor";

        return Ok(new {
            d.DeviceCode, d.Brand, d.Model, d.Side,
            PatientName = d.Patient.FullName,
            DailyUsage  = new {
                HoursPerDay          = d.DailyUsageHours,
                RecommendedHours     = recommended,
                CompliancePercent    = pct,
                ComplianceStatus     = status,
                WeeklyUsageDays      = d.WeeklyUsageDays,
                EstimatedWeeklyHours = Math.Round(d.DailyUsageHours * d.WeeklyUsageDays, 1)
            },
            Recommendation = pct >= 80
                ? "Patient is wearing the device consistently."
                : pct >= 50
                    ? "Usage below target. Discuss at next appointment."
                    : "Very low usage. Follow-up call recommended."
        });
    }

    /// <summary>All devices below battery threshold</summary>
    [HttpGet("alerts/low-battery")]
    public async Task<IActionResult> GetLowBattery([FromQuery] int threshold = 30)
    {
        var list = await _db.Devices.Include(d => d.Patient)
            .Where(d => d.BatteryLevel < threshold && d.Status != "Inactive")
            .OrderBy(d => d.BatteryLevel)
            .Select(d => new {
                d.DeviceCode, d.Brand, d.Model, d.Side, d.BatteryLevel,
                BatteryStatus = BatteryLabel(d.BatteryLevel),
                IsCritical    = d.BatteryLevel < 15,
                Patient       = new { d.Patient.PatientCode, d.Patient.FullName, d.Patient.Phone, d.Patient.Audiologist }
            }).ToListAsync();

        return Ok(new { TotalAlerts = list.Count, CriticalCount = list.Count(x => x.IsCritical), Threshold = $"Below {threshold}%", Devices = list });
    }

    /// <summary>All devices with active connectivity issues</summary>
    [HttpGet("alerts/connectivity")]
    public async Task<IActionResult> GetConnectivity()
    {
        var list = await _db.Devices.Include(d => d.Patient)
            .Where(d => d.HasConnectivityIssue)
            .OrderByDescending(d => d.LastSyncDate)
            .Select(d => new {
                d.DeviceCode, d.Brand, d.Model, d.Side, d.ConnectivityStatus,
                LastSync       = d.LastSyncDate,
                HoursSinceSync = (int)(DateTime.Now - d.LastSyncDate).TotalHours,
                Patient        = new { d.Patient.PatientCode, d.Patient.FullName, d.Patient.Phone }
            }).ToListAsync();

        return Ok(new { TotalIssues = list.Count, Devices = list });
    }

    /// <summary>Devices overdue or due for service within 30 days</summary>
    [HttpGet("alerts/maintenance-due")]
    public async Task<IActionResult> GetMaintenanceDue()
    {
        var today    = DateTime.Today;
        var upcoming = today.AddDays(30);

        var list = await _db.Devices.Include(d => d.Patient)
            .Where(d => d.NextServiceDue <= upcoming && d.Status != "Inactive")
            .OrderBy(d => d.NextServiceDue)
            .Select(d => new {
                d.DeviceCode, d.Brand, d.Model, d.Side, d.Status,
                d.LastServiceDate, d.NextServiceDue,
                IsOverdue    = d.NextServiceDue < today,
                DaysUntilDue = (int)(d.NextServiceDue - today).TotalDays,
                Patient      = new { d.Patient.PatientCode, d.Patient.FullName, d.Patient.Audiologist }
            }).ToListAsync();

        return Ok(new { TotalDue = list.Count, OverdueCount = list.Count(x => x.IsOverdue), DueWithin30Days = list.Count(x => !x.IsOverdue), Devices = list });
    }

    private static string BatteryLabel(int level) =>
        level >= 70 ? "Good" : level >= 30 ? "Moderate" : level >= 15 ? "Low" : "Critical";

    private static List<string> BuildAlerts(Models.Device d)
    {
        var a = new List<string>();
        if (d.BatteryLevel < 15)      a.Add("CRITICAL: Battery below 15% — charge immediately");
        else if (d.BatteryLevel < 30) a.Add("WARNING: Low battery — charge soon");
        if (d.Status == "Faulty")          a.Add("FAULT: Device reported as non-functional");
        if (d.Status == "Needs Service")   a.Add("SERVICE: Maintenance overdue");
        if (d.NextServiceDue < DateTime.Today) a.Add($"OVERDUE: Service was due {d.NextServiceDue:yyyy-MM-dd}");
        if (d.HasConnectivityIssue)        a.Add("CONNECTIVITY: Bluetooth issue reported");
        if (d.WarrantyExpiry < DateTime.Today) a.Add("WARRANTY: Device warranty has expired");
        return a;
    }
}
