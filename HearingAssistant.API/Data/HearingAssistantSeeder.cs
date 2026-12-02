using HearingAssistant.API.Models;

namespace HearingAssistant.API.Data;

public static class HearingAssistantSeeder
{
    public static void Seed(HearingAssistantDbContext db)
    {
        if (db.Patients.Any()) return;

        var rng = new Random(99);

        var audiologists = new[] {
            "Dr. Sofia Holm", "Dr. Michael Bauer",
            "Dr. Emma Walsh",  "Dr. James Carter", "Dr. Priya Nair"
        };
        // Oticon and GN ReSound appear twice, so about 80% of devices are from these two brands.
        // The list keeps 5 items on purpose: this keeps all other seeded numbers the same.
        var brands = new[] { "Oticon", "GN ReSound", "Oticon", "GN ReSound", "Widex" };
        var modelsByBrand = new Dictionary<string, string[]>
        {
            ["Oticon"]     = new[] { "More 1 miniRITE R", "Real 1 RITE", "Intent 1 miniRITE R" },
            ["GN ReSound"] = new[] { "OMNIA 9 RIC", "ONE 9 M&RIE", "LiNX Quattro 9" },
            ["Widex"]      = new[] { "Moment Sheer 440", "Moment RIC 10 D", "Evoke Fusion 2 440" }
        };
        var deviceTypes  = new[] { "RIC", "BTE", "RIC", "RIC", "ITE" };
        var diagnoses    = new[] {
            "Bilateral sensorineural hearing loss",
            "Right-sided conductive hearing loss",
            "Presbycusis — bilateral age-related loss",
            "Tinnitus with mild high-frequency loss",
            "Noise-induced hearing loss",
            "Mixed hearing loss — right ear",
            "Unilateral sensorineural loss — left ear",
            "Moderate bilateral hearing loss"
        };
        var lossTypes  = new[] { "Sensorineural", "Conductive", "Mixed" };
        var lossGrades = new[] { "Mild", "Moderate", "Severe", "Profound" };
        var programs   = new[] { "AutoSense 4.0", "SpeechSensor", "Music", "Restaurant", "Outdoor", "TV Streamer", "Notch Therapy" };
        var noiseOpts  = new[] { "Off", "Low", "Medium", "High" };
        var connStates = new[] { "Connected", "Connected", "Connected", "Disconnected", "Intermittent" };
        var locations  = new[] { "Main Clinic — Room 3", "North Branch", "Telehealth" };
        var apptTypes  = new[] { "Follow-up", "Fitting", "Maintenance", "Consultation", "Hearing Test" };

        var pData = new[] {
            ("Anna","Larsen","Female","Copenhagen","Denmark"),
            ("Erik","Svensson","Male","Stockholm","Sweden"),
            ("Maria","Christensen","Female","Aarhus","Denmark"),
            ("Lars","Nielsen","Male","Oslo","Norway"),
            ("Sophie","Andersen","Female","Helsinki","Finland"),
            ("Thomas","Hansen","Male","Berlin","Germany"),
            ("Emma","Holm","Female","Amsterdam","Netherlands"),
            ("Jonas","Jensen","Male","Brussels","Belgium"),
            ("Ingrid","Berg","Female","Zurich","Switzerland"),
            ("Henrik","Lindqvist","Male","Vienna","Austria"),
            ("Astrid","Johansson","Female","Copenhagen","Denmark"),
            ("Mikael","Eriksson","Male","Gothenburg","Sweden"),
            ("Lena","Magnusson","Female","Malmö","Sweden"),
            ("Oskar","Gustafsson","Male","Uppsala","Sweden"),
            ("Maja","Olsson","Female","Bergen","Norway"),
            ("Fredrik","Persson","Male","Trondheim","Norway"),
            ("Karin","Nilsson","Female","Tampere","Finland"),
            ("Anders","Karlsson","Male","Espoo","Finland"),
            ("Britta","Björk","Female","Munich","Germany"),
            ("Nils","Strand","Male","Hamburg","Germany"),
            ("Clara","Müller","Female","Frankfurt","Germany"),
            ("Stefan","Weber","Male","Cologne","Germany"),
            ("Hilde","Schmidt","Female","Düsseldorf","Germany"),
            ("Jens","Fischer","Male","Stuttgart","Germany"),
            ("Petra","Wagner","Female","Leipzig","Germany")
        };

        var patients        = new List<Patient>();
        var devices         = new List<Device>();
        var appointments    = new List<Appointment>();
        var supportTickets  = new List<SupportTicket>();
        var serviceTickets  = new List<ServiceTicket>();
        var maintenanceRecs = new List<MaintenanceRecord>();

        int dCode = 1, stNum = 1001, svcNum = 2001;

        for (int i = 0; i < pData.Length; i++)
        {
            var (fn, ln, gender, city, country) = pData[i];
            var patient = new Patient {
                PatientCode      = $"P{(i+1):D3}",
                FirstName        = fn, LastName = ln, Gender = gender,
                Age              = rng.Next(38, 84),
                Email            = $"{fn.ToLower()}.{ln.ToLower()}@mail.com",
                Phone            = $"+{rng.Next(44,49)} {rng.Next(100,999)} {rng.Next(1000000,9999999)}",
                Diagnosis        = diagnoses[rng.Next(diagnoses.Length)],
                HearingLossType  = lossTypes[rng.Next(lossTypes.Length)],
                HearingLossGrade = lossGrades[rng.Next(lossGrades.Length)],
                Audiologist      = audiologists[rng.Next(audiologists.Length)],
                City = city, Country = country,
                RegisteredDate   = DateTime.Today.AddDays(-rng.Next(90,1400)),
                IsActive         = true
            };
            patients.Add(patient);

            bool bilateral = rng.Next(4) != 0;
            var sides = bilateral ? new[]{"Left","Right"} : new[]{rng.Next(2)==0?"Left":"Right"};
            string brand = brands[rng.Next(brands.Length)];
            string model = modelsByBrand[brand][rng.Next(modelsByBrand[brand].Length)];

            foreach (var side in sides)
            {
                int      battery   = rng.Next(5, 100);
                DateTime lastSvc   = DateTime.Today.AddDays(-rng.Next(20, 500));
                DateTime nextSvc   = lastSvc.AddMonths(6);
                bool     connIssue = rng.Next(8) == 0;
                DateTime purchase  = DateTime.Today.AddDays(-rng.Next(200, 900));
                string   status    = "Active";
                if (nextSvc < DateTime.Today && rng.Next(3) == 0) status = "Needs Service";
                if (rng.Next(12) == 0) status = "Faulty";

                var device = new Device {
                    DeviceCode           = $"D{dCode:D3}",
                    PatientId            = i + 1,
                    Brand                = brand,
                    Model                = $"{brand} {model}",
                    SerialNumber         = $"{brand[..2].ToUpper()}-{DateTime.Today.Year}-{side[0]}-{rng.Next(10000,99999)}",
                    DeviceType           = deviceTypes[rng.Next(deviceTypes.Length)],
                    Side                 = side,
                    FirmwareVersion      = $"v{rng.Next(3,7)}.{rng.Next(0,9)}.{rng.Next(0,9)}",
                    BatteryLevel         = battery,
                    BatteryType          = rng.Next(3)==0?"Disposable":"Rechargeable",
                    Status               = status,
                    ConnectivityStatus   = connIssue ? connStates[rng.Next(3,5)] : "Connected",
                    HasConnectivityIssue = connIssue,
                    DailyUsageHours      = Math.Round(rng.NextDouble()*11+2, 1),
                    WeeklyUsageDays      = rng.Next(3, 8),
                    CurrentProgram       = programs[rng.Next(programs.Length)],
                    VolumeLevel          = rng.Next(1, 9),
                    NoiseReduction       = noiseOpts[rng.Next(noiseOpts.Length)],
                    PurchaseDate         = purchase,
                    WarrantyExpiry       = purchase.AddYears(3),
                    LastServiceDate      = lastSvc,
                    NextServiceDue       = nextSvc,
                    LastSyncDate         = DateTime.Now.AddHours(-rng.Next(1, 96))
                };
                devices.Add(device);

                maintenanceRecs.Add(new MaintenanceRecord {
                    DeviceId       = dCode, ServiceDate = lastSvc, ServiceType = "Routine",
                    TechnicianName = "James Reeves",
                    WorkPerformed  = "Full clean, receiver inspection, firmware update, program verification",
                    NextDueDate    = nextSvc
                });

                if (status is "Needs Service" or "Faulty")
                    serviceTickets.Add(new ServiceTicket {
                        TicketNumber = $"SVC-{svcNum++}", DeviceId = dCode,
                        ServiceType  = status=="Faulty"?"Repair":"Routine",
                        Description  = status=="Faulty"?"Device reported non-functional":"Six-month routine service overdue",
                        Priority = status=="Faulty"?"High":"Normal", Status="Open",
                        CreatedAt = DateTime.Now.AddDays(-rng.Next(1,20))
                    });

                if (connIssue)
                    supportTickets.Add(new SupportTicket {
                        TicketNumber = $"TKT-{stNum++}", PatientId = i+1, DeviceId = dCode,
                        IssueType    = "Connectivity",
                        Description  = $"Patient reports intermittent Bluetooth disconnection on {side} device ({brand} {model})",
                        Priority="Normal", Status="Open",
                        CreatedAt  = DateTime.Now.AddDays(-rng.Next(1,14)),
                        AssignedTo = "Level 1 Support"
                    });

                if (battery < 20)
                    supportTickets.Add(new SupportTicket {
                        TicketNumber = $"TKT-{stNum++}", PatientId = i+1, DeviceId = dCode,
                        IssueType    = "Battery",
                        Description  = $"Critical battery alert on {side} device — {battery}% remaining",
                        Priority     = battery<10?"Critical":"High", Status="Open",
                        CreatedAt    = DateTime.Now.AddHours(-rng.Next(1,24)),
                        AssignedTo   = "Clinic Staff"
                    });

                dCode++;
            }

            appointments.Add(new Appointment {
                PatientId       = i+1,
                AppointmentType = apptTypes[rng.Next(apptTypes.Length)],
                ScheduledAt     = DateTime.Today.AddDays(rng.Next(1,45)).AddHours(rng.Next(8,17)).AddMinutes(rng.Next(0,4)*15),
                Audiologist     = patient.Audiologist,
                Status="Scheduled", Location=locations[rng.Next(locations.Length)], Notes="",
                CreatedAt = DateTime.Now.AddDays(-rng.Next(1,10))
            });
        }

        db.Patients.AddRange(patients); db.SaveChanges();
        db.Devices.AddRange(devices);   db.SaveChanges();
        db.Appointments.AddRange(appointments);
        db.MaintenanceRecords.AddRange(maintenanceRecs); db.SaveChanges();
        db.SupportTickets.AddRange(supportTickets);
        db.ServiceTickets.AddRange(serviceTickets);     db.SaveChanges();
    }
}
