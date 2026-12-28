using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data.Administration;

public static class DirectoryDemoSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.Departments.AnyAsync() || await db.Doctors.AnyAsync())
            return;

        var emails = new[] { MedicalDemoSeeder.DoctorEmail, MedicalDemoSeeder.OtherDoctorEmail };
        var users = await db.Users.Where(user => user.Email != null && emails.Contains(user.Email)).ToListAsync();
        if (users.Count != emails.Length)
            return;

        var generalMedicine = new Department { Name = "General Medicine" };
        var cardiology = new Department { Name = "Cardiology" };
        var specialties = new[]
        {
            new Specialty { Name = "Family Medicine" },
            new Specialty { Name = "Cardiology" }
        };

        for (var i = 0; i < emails.Length; i++)
        {
            var user = users.Single(u => u.Email == emails[i]);
            var doctor = new Doctor
            {
                User = user,
                Department = i == 0 ? generalMedicine : cardiology,
                LicenseNumber = $"DEMO-{i + 1:000}",
                ConsultationFee = i == 0 ? 50m : 75m,
                Specialties = [specialties[i]]
            };
            db.Doctors.Add(doctor);
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
                db.Availability.Add(new Availability { Doctor = doctor, Day = day });
        }

        var patientEmails = new[] { MedicalDemoSeeder.PatientEmail, MedicalDemoSeeder.OtherPatientEmail };
        var patientIds = await db.Users.Where(u => u.Email != null && patientEmails.Contains(u.Email) &&
                !db.Patients.Any(patient => patient.UserId == u.Id))
            .Select(u => u.Id).ToListAsync();
        db.Patients.AddRange(patientIds.Select(id => new Patient { UserId = id }));
        await db.SaveChangesAsync();
    }
}
