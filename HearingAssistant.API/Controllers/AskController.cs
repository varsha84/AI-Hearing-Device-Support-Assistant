using System.Text.RegularExpressions;
using HearingAssistant.API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HearingAssistant.API.Controllers;

public class AskRequest
{
    public string Question { get; set; } = "";
}

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AskController : ControllerBase
{
    private readonly HearingAssistantDbContext _db;
    public AskController(HearingAssistantDbContext db) => _db = db;

    /// <summary>Free demo: answers a plain-English question using simple keyword rules (no AI)</summary>
    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] AskRequest req)
    {
        var question = (req.Question ?? "").Trim();
        if (question.Length == 0 || question.Length > 300)
            return Ok(new { answer = HelpText(), tool = "help" });

        var text = question.ToLower();

        // Look for a device code (D032) or a patient code (P001) in the question
        var deviceMatch  = Regex.Match(question, @"\bD\d{3}\b", RegexOptions.IgnoreCase);
        var patientMatch = Regex.Match(question, @"\bP\d{3}\b", RegexOptions.IgnoreCase);

        // 1) A specific device
        if (deviceMatch.Success)
        {
            var code = deviceMatch.Value.ToUpper();
            if (text.Contains("battery")) return Ok(await DeviceBattery(code));
            if (text.Contains("usage") || text.Contains("hours") || text.Contains("used")) return Ok(await DeviceUsage(code));
            return Ok(await DeviceStatus(code));
        }

        // 2) A specific patient
        if (patientMatch.Success)
        {
            var code = patientMatch.Value.ToUpper();
            if (text.Contains("appointment")) return Ok(await UpcomingAppointments(code));
            return Ok(await PatientProfile(code));
        }

        // 3) Questions about all devices
        if (text.Contains("battery")) return Ok(await LowBattery(text));
        if (text.Contains("bluetooth") || text.Contains("connect") || text.Contains("sync")) return Ok(await ConnectivityIssues());
        if (text.Contains("maintenance") || text.Contains("service") || text.Contains("overdue")) return Ok(await MaintenanceDue());
        if (text.Contains("appointment")) return Ok(await UpcomingAppointments(null));

        return Ok(new { answer = HelpText(), tool = "help" });
    }

    // ---------- Each method answers one kind of question ----------

    private async Task<object> LowBattery(string text)
    {
        // "below 15%" -> 15. If no number is given, use 30.
        int threshold = 30;
        var m = Regex.Match(text, @"(\d{1,3})\s*%");
        if (m.Success) threshold = int.Parse(m.Groups[1].Value);

        var devices = await _db.Devices.Include(d => d.Patient)
            .Where(d => d.BatteryLevel < threshold && d.Status != "Inactive")
            .OrderBy(d => d.BatteryLevel)
            .ToListAsync();

        var answer = $"{devices.Count} device(s) with battery below {threshold}%:\n";
        foreach (var d in devices)
            answer += $"- {d.DeviceCode}: {d.Brand} {d.Model} ({d.Side}), {d.BatteryLevel}% - {d.Patient.FullName} ({d.Patient.PatientCode}), {d.Patient.Audiologist}\n";

        return new { answer, tool = "get_low_battery_alerts" };
    }

    private async Task<object> ConnectivityIssues()
    {
        var devices = await _db.Devices.Include(d => d.Patient)
            .Where(d => d.HasConnectivityIssue)
            .ToListAsync();

        var answer = $"{devices.Count} device(s) with connectivity issues:\n";
        foreach (var d in devices)
            answer += $"- {d.DeviceCode}: {d.Brand} {d.Model} ({d.Side}), {d.ConnectivityStatus} - {d.Patient.FullName} ({d.Patient.PatientCode})\n";

        return new { answer, tool = "get_connectivity_issues" };
    }

    private async Task<object> MaintenanceDue()
    {
        var today  = DateTime.Today;
        var inDays = today.AddDays(30);

        var devices = await _db.Devices.Include(d => d.Patient)
            .Where(d => d.NextServiceDue <= inDays && d.Status != "Inactive")
            .OrderBy(d => d.NextServiceDue)
            .ToListAsync();

        var answer = $"{devices.Count} device(s) overdue or due for service within 30 days (showing the first 10):\n";
        foreach (var d in devices.Take(10))
        {
            var state = d.NextServiceDue < today ? "OVERDUE" : "due soon";
            answer += $"- {d.DeviceCode}: {d.Brand} {d.Model} ({d.Side}), service due {d.NextServiceDue:yyyy-MM-dd} ({state}) - {d.Patient.FullName}\n";
        }

        return new { answer, tool = "get_maintenance_due" };
    }

    private async Task<object> UpcomingAppointments(string? patientCode)
    {
        var today  = DateTime.Today;
        var inDays = today.AddDays(30);

        var query = _db.Appointments.Include(a => a.Patient)
            .Where(a => a.Status == "Scheduled" && a.ScheduledAt >= today && a.ScheduledAt <= inDays);

        if (patientCode != null)
            query = query.Where(a => a.Patient.PatientCode == patientCode);

        var list = await query.OrderBy(a => a.ScheduledAt).ToListAsync();

        var who = patientCode ?? "all patients";
        var answer = $"{list.Count} upcoming appointment(s) in the next 30 days for {who} (showing the first 10):\n";
        foreach (var a in list.Take(10))
            answer += $"- {a.ScheduledAt:yyyy-MM-dd HH:mm}: {a.AppointmentType} - {a.Patient.FullName} ({a.Patient.PatientCode}) with {a.Audiologist}, {a.Location}\n";

        return new { answer, tool = "get_upcoming_appointments" };
    }

    private async Task<object> PatientProfile(string code)
    {
        var p = await _db.Patients.Include(x => x.Devices)
            .FirstOrDefaultAsync(x => x.PatientCode == code);
        if (p == null) return new { answer = $"I could not find patient {code}.", tool = "get_patient" };

        var answer = $"{p.FullName} ({p.PatientCode}), age {p.Age}, {p.City}, {p.Country}\n" +
                     $"Diagnosis: {p.Diagnosis} ({p.HearingLossType}, {p.HearingLossGrade})\n" +
                     $"Audiologist: {p.Audiologist}\n" +
                     $"Devices ({p.Devices.Count}):\n";
        foreach (var d in p.Devices)
            answer += $"- {d.DeviceCode}: {d.Brand} {d.Model} ({d.Side}), status {d.Status}, battery {d.BatteryLevel}%\n";

        return new { answer, tool = "get_patient" };
    }

    private async Task<object> DeviceStatus(string code)
    {
        var d = await _db.Devices.Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.DeviceCode == code);
        if (d == null) return new { answer = $"I could not find device {code}.", tool = "get_device_status" };

        var answer = $"{d.DeviceCode}: {d.Brand} {d.Model} ({d.Side}), owner {d.Patient.FullName} ({d.Patient.PatientCode})\n" +
                     $"- Status: {d.Status}\n" +
                     $"- Battery: {d.BatteryLevel}%\n" +
                     $"- Connectivity: {d.ConnectivityStatus}\n" +
                     $"- Firmware: {d.FirmwareVersion}\n" +
                     $"- Next service due: {d.NextServiceDue:yyyy-MM-dd}\n";

        return new { answer, tool = "get_device_status" };
    }

    private async Task<object> DeviceBattery(string code)
    {
        var d = await _db.Devices.Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.DeviceCode == code);
        if (d == null) return new { answer = $"I could not find device {code}.", tool = "get_battery_status" };

        var advice = d.BatteryLevel < 15 ? "Critical - charge immediately."
                   : d.BatteryLevel < 30 ? "Low - charge before next use."
                   : "Battery level is fine.";

        var answer = $"{d.DeviceCode} ({d.Brand} {d.Model}, {d.Side}) of {d.Patient.FullName}: battery {d.BatteryLevel}% ({d.BatteryType}). {advice}";
        return new { answer, tool = "get_battery_status" };
    }

    private async Task<object> DeviceUsage(string code)
    {
        var d = await _db.Devices.Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.DeviceCode == code);
        if (d == null) return new { answer = $"I could not find device {code}.", tool = "get_device_usage" };

        var percent = Math.Min((int)(d.DailyUsageHours / 10.0 * 100), 100);
        var answer = $"{d.DeviceCode} ({d.Brand} {d.Model}, {d.Side}) of {d.Patient.FullName}: " +
                     $"{d.DailyUsageHours} hours per day, {d.WeeklyUsageDays} days per week. " +
                     $"That is {percent}% of the recommended 10 hours per day.";
        return new { answer, tool = "get_device_usage" };
    }

    private static string HelpText()
    {
        return "I did not understand that question. This free demo understands simple questions like:\n" +
               "- Which devices have battery below 15%?\n" +
               "- Which devices have Bluetooth connectivity issues?\n" +
               "- Which devices are overdue for maintenance?\n" +
               "- Show upcoming appointments\n" +
               "- Tell me about patient P001\n" +
               "- What is the status of device D007?\n" +
               "- How many hours is device D007 used per day?";
    }
}
