namespace HearingAssistant.API.Models;

public class Device
{
    public int Id { get; set; }
    public string DeviceCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceType { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public string FirmwareVersion { get; set; } = string.Empty;
    public int BatteryLevel { get; set; }
    public string BatteryType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ConnectivityStatus { get; set; } = string.Empty;
    public bool HasConnectivityIssue { get; set; }
    public double DailyUsageHours { get; set; }
    public int WeeklyUsageDays { get; set; }
    public string CurrentProgram { get; set; } = string.Empty;
    public int VolumeLevel { get; set; }
    public string NoiseReduction { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public DateTime WarrantyExpiry { get; set; }
    public DateTime LastServiceDate { get; set; }
    public DateTime NextServiceDue { get; set; }
    public DateTime LastSyncDate { get; set; }

    public Patient Patient { get; set; } = null!;
    public ICollection<ServiceTicket> ServiceTickets { get; set; } = new List<ServiceTicket>();
    public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
}
