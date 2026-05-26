namespace HearingAssistant.API.Models;

public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string AppointmentType { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public string Audiologist { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public Patient Patient { get; set; } = null!;
}

public class SupportTicket
{
    public int Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public int? DeviceId { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string AssignedTo { get; set; } = string.Empty;
    public string Resolution { get; set; } = string.Empty;
    public Patient Patient { get; set; } = null!;
    public Device? Device { get; set; }
}

public class ServiceTicket
{
    public int Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int DeviceId { get; set; }
    public string ServiceType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string TechnicianNotes { get; set; } = string.Empty;
    public Device Device { get; set; } = null!;
}

public class MaintenanceRecord
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public DateTime ServiceDate { get; set; }
    public string ServiceType { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public string WorkPerformed { get; set; } = string.Empty;
    public DateTime NextDueDate { get; set; }
    public Device Device { get; set; } = null!;
}
