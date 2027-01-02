using System.ComponentModel.DataAnnotations;
using Hospital_Management_System.Data.Administration;

namespace Hospital_Management_System.Services.Appointments;

public static class AppointmentRules
{
    public static void ValidateTime(
        DateTime startTime,
        DateTime endTime,
        DateTime now)
    {
        if (startTime <= now)
            throw new ValidationException(
                "Appointments cannot be booked in the past.");

        if (endTime <= startTime)
            throw new ValidationException(
                "End time must be after start time.");

        if (startTime.Date != endTime.Date)
            throw new ValidationException(
                "An appointment must end on the same day.");
    }

    public static void ValidateAvailability(
        int doctorId,
        DateTime startTime,
        DateTime endTime,
        IEnumerable<Availability> schedules)
    {
        bool valid = schedules.Any(a =>
        {
            var workingStart = startTime.Date.Add(
                a.StartTime.ToTimeSpan());

            var workingEnd = startTime.Date.Add(
                a.EndTime.ToTimeSpan());

            return a.DoctorId == doctorId &&
                   a.Day == startTime.DayOfWeek &&
                   a.SlotMinutes > 0 &&
                   startTime >= workingStart &&
                   endTime <= workingEnd &&
                   endTime - startTime ==
                       TimeSpan.FromMinutes(a.SlotMinutes) &&
                   (startTime - workingStart).Ticks %
                       TimeSpan.FromMinutes(a.SlotMinutes).Ticks == 0;
        });

        if (!valid)
            throw new ValidationException(
                "The selected time is outside the doctor's availability.");
    }

    public static void ValidateConflicts(
        bool onLeave,
        bool doctorOccupied,
        bool patientOccupied)
    {
        if (onLeave)
            throw new ValidationException(
                "The doctor is on leave during this period.");

        if (doctorOccupied)
            throw new ValidationException(
                "The doctor already has an appointment during this period.");

        if (patientOccupied)
            throw new ValidationException(
                "The patient already has an appointment during this period.");
    }
}