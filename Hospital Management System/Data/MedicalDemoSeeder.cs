using Hospital_Management_System.Data.Medical;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data;

public static class MedicalDemoSeeder
{
    public const string DoctorEmail = "doctor.cole@hospital.local";
    public const string OtherDoctorEmail = "doctor.okonkwo@hospital.local";
    public const string PatientEmail = "jordan.lee@hospital.local";
    public const string OtherPatientEmail = "samir.patel@hospital.local";
    public const string DemoPassword = "Clinic#2026a";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, CancellationToken cancellationToken = default)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        var password = config["SeedClinical:Password"];
        if (string.IsNullOrWhiteSpace(password))
            password = DemoPassword;

        var coleId = await EnsureUserAsync(users, DoctorEmail, "Doctor", password);
        var okonkwoId = await EnsureUserAsync(users, OtherDoctorEmail, "Doctor", password);
        var leeId = await EnsureUserAsync(users, PatientEmail, "Patient", password);
        var patelId = await EnsureUserAsync(users, OtherPatientEmail, "Patient", password);

        if (!await db.Medicines.AnyAsync(cancellationToken))
        {
            db.Medicines.AddRange(
                new Medicine { Name = "Amoxicillin", Strength = "500 mg", Form = "Capsule", UnitPrice = 0.40m, IsActive = true },
                new Medicine { Name = "Paracetamol", Strength = "500 mg", Form = "Tablet", UnitPrice = 0.10m, IsActive = true },
                new Medicine { Name = "Ibuprofen", Strength = "200 mg", Form = "Tablet", UnitPrice = 0.15m, IsActive = true },
                new Medicine { Name = "Omeprazole", Strength = "20 mg", Form = "Capsule", UnitPrice = 0.35m, IsActive = true });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.IntegrationAppointments.AnyAsync(appointment => appointment.DemoKey != null, cancellationToken))
        {
            var today = DateTime.UtcNow.Date;
            db.IntegrationAppointments.AddRange(
                new IntegrationAppointment
                {
                    DemoKey = "demo-cole-lee",
                    PatientUserId = leeId,
                    PatientName = "Jordan Lee",
                    DoctorUserId = coleId,
                    DoctorName = "Dr. Amari Cole",
                    ScheduledAt = Utc(today, 9, 0),
                    Status = "Confirmed"
                },
                new IntegrationAppointment
                {
                    DemoKey = "demo-cole-patel",
                    PatientUserId = patelId,
                    PatientName = "Samir Patel",
                    DoctorUserId = coleId,
                    DoctorName = "Dr. Amari Cole",
                    ScheduledAt = Utc(today, 10, 30),
                    Status = "Confirmed"
                },
                new IntegrationAppointment
                {
                    DemoKey = "demo-okonkwo-lee",
                    PatientUserId = leeId,
                    PatientName = "Jordan Lee",
                    DoctorUserId = okonkwoId,
                    DoctorName = "Dr. Noah Okonkwo",
                    ScheduledAt = Utc(today, 14, 0),
                    Status = "Confirmed"
                });
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static DateTime Utc(DateTime day, int hour, int minute) =>
        DateTime.SpecifyKind(day.AddHours(hour).AddMinutes(minute), DateTimeKind.Utc);

    private static async Task<string> EnsureUserAsync(
        UserManager<ApplicationUser> users,
        string email,
        string role,
        string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create demo user '{email}': {string.Join(", ", created.Errors.Select(error => error.Description))}");
            }
        }

        if (!await users.IsInRoleAsync(user, role))
        {
            var added = await users.AddToRoleAsync(user, role);
            if (!added.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to assign role '{role}' to '{email}': {string.Join(", ", added.Errors.Select(error => error.Description))}");
            }
        }

        return user.Id;
    }
}
