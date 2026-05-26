namespace HearingAssistant.API.Models;

public class Patient
{
    public int Id { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public int Age { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string HearingLossType { get; set; } = string.Empty;
    public string HearingLossGrade { get; set; } = string.Empty;
    public string Audiologist { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public DateTime RegisteredDate { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Device> Devices { get; set; } = new List<Device>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
}
