using HearingAssistant.API.Models;
using Microsoft.EntityFrameworkCore;

namespace HearingAssistant.API.Data;

public class HearingAssistantDbContext : DbContext
{
    public HearingAssistantDbContext(DbContextOptions<HearingAssistantDbContext> options)
        : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<ServiceTicket> ServiceTickets => Set<ServiceTicket>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Patient>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.PatientCode).IsRequired().HasMaxLength(20);
            e.HasIndex(p => p.PatientCode).IsUnique();
            e.Ignore(p => p.FullName);
        });

        mb.Entity<Device>(e =>
        {
            e.HasKey(d => d.Id);
            e.Property(d => d.DeviceCode).IsRequired().HasMaxLength(20);
            e.HasIndex(d => d.DeviceCode).IsUnique();
            e.HasOne(d => d.Patient)
             .WithMany(p => p.Devices)
             .HasForeignKey(d => d.PatientId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Appointment>(e =>
        {
            e.HasOne(a => a.Patient)
             .WithMany(p => p.Appointments)
             .HasForeignKey(a => a.PatientId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<SupportTicket>(e =>
        {
            e.HasOne(t => t.Patient)
             .WithMany(p => p.SupportTickets)
             .HasForeignKey(t => t.PatientId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.Device)
             .WithMany()
             .HasForeignKey(t => t.DeviceId)
             .OnDelete(DeleteBehavior.NoAction);
        });

        mb.Entity<ServiceTicket>(e =>
        {
            e.HasOne(t => t.Device)
             .WithMany(d => d.ServiceTickets)
             .HasForeignKey(t => t.DeviceId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<MaintenanceRecord>(e =>
        {
            e.HasOne(m => m.Device)
             .WithMany(d => d.MaintenanceRecords)
             .HasForeignKey(m => m.DeviceId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
