using Hospital_Management_System.Data.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data;

public static class PatientAppointmentDemoSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext db)
    {
        var now = DateTime.UtcNow;
        var hospitalNow = now.AddHours(1);

        // 1. Complete existing demo patient profiles.

        var patients = await db.Patients
            .Include(p => p.User)
            .Where(p =>
                p.User != null &&
                (p.User.Email == "jordan.lee@hospital.local" ||
                 p.User.Email == "samir.patel@hospital.local"))
            .ToListAsync();

        foreach (var patient in patients)
        {
            var isJordan =
                patient.User!.Email ==
                "jordan.lee@hospital.local";

            if (string.IsNullOrWhiteSpace(patient.FirstName))
                patient.FirstName = isJordan ? "Jordan" : "Samir";

            if (string.IsNullOrWhiteSpace(patient.LastName))
                patient.LastName = isJordan ? "Lee" : "Patel";

            patient.Email ??= patient.User.Email;

            if (patient.CreatedAt == default)
                patient.CreatedAt = now;
        }

        await db.SaveChangesAsync();

        // 2. Avoid creating duplicate demo appointments.

        if (await db.Appointments.AnyAsync())
            return;

        // 3. Retrieve existing doctors and schedules.

        var doctors = await db.Doctors
            .OrderBy(d => d.Id)
            .ToListAsync();

        if (patients.Count == 0 || doctors.Count == 0)
            return;

        var schedules = await db.Availability
            .AsNoTracking()
            .ToListAsync();

        var leaves = await db.DoctorLeaves
            .AsNoTracking()
            .ToListAsync();

        var createdAppointments = new List<Appointment>();

        // 4. Create valid future demo appointments.

        for (int i = 0; i < patients.Count; i++)
        {
            var patient = patients[i];
            var doctor = doctors[i % doctors.Count];

            bool booked = false;

            for (int day = 1; day <= 30 && !booked; day++)
            {
                var date = hospitalNow.Date.AddDays(day);

                var workingHours = schedules
                    .Where(s =>
                        s.DoctorId == doctor.Id &&
                        s.Day == date.DayOfWeek &&
                        s.SlotMinutes > 0)
                    .OrderBy(s => s.StartTime)
                    .ToList();

                foreach (var schedule in workingHours)
                {
                    var start = date.Add(
                        schedule.StartTime.ToTimeSpan());

                    var closingTime = date.Add(
                        schedule.EndTime.ToTimeSpan());

                    while (start.AddMinutes(schedule.SlotMinutes)
                           <= closingTime)
                    {
                        var end = start.AddMinutes(
                            schedule.SlotMinutes);

                        bool onLeave = leaves.Any(l =>
                            l.DoctorId == doctor.Id &&
                            l.StartDate < end &&
                            l.EndDate > start);

                        bool overlap = createdAppointments.Any(a =>
                            (a.DoctorId == doctor.Id ||
                             a.PatientId == patient.Id) &&
                            a.StartTime < end &&
                            a.EndTime > start);

                        if (!onLeave && !overlap)
                        {
                            var appointment = new Appointment
                            {
                                PatientId = patient.Id,
                                DoctorId = doctor.Id,
                                StartTime = start,
                                EndTime = end,

                                Reason = i == 0
                                    ? "General medical check-up"
                                    : "Routine consultation",

                                Status = i == 0
                                    ? AppointmentStatus.Confirmed
                                    : AppointmentStatus.Pending,

                                CreatedByUserId = patient.UserId,
                                CreatedAt = now,

                                ConfirmedAt = i == 0
                                    ? now
                                    : null
                            };

                            db.Appointments.Add(appointment);

                            createdAppointments.Add(appointment);

                            if (i == 0 &&
                                !string.IsNullOrWhiteSpace(
                                    patient.UserId))
                            {
                                db.Notifications.Add(
                                    new Notification
                                    {
                                        UserId = patient.UserId,

                                        Appointment = appointment,

                                        Title =
                                            "Appointment Confirmed",

                                        Message =
                                            $"Your appointment on " +
                                            $"{start:dd/MM/yyyy} at " +
                                            $"{start:HH:mm} " +
                                            $"has been confirmed.",

                                        IsRead = false,
                                        CreatedAt = now
                                    });
                            }

                            booked = true;
                            break;
                        }

                        start = end;
                    }

                    if (booked)
                        break;
                }
            }
        }

        await db.SaveChangesAsync();
    }
}