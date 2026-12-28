using Hospital_Management_System.Data.Administration;

namespace Hospital_Management_System.Services.Administration;

public static class ScheduleRules
{
    public static bool IsValid(Availability period) =>
        period.EndTime > period.StartTime && period.SlotMinutes > 0 &&
        period.EndTime - period.StartTime >= TimeSpan.FromMinutes(period.SlotMinutes);

    public static bool Overlaps(Availability first, Availability second) =>
        first.DoctorId == second.DoctorId && first.Day == second.Day &&
        first.StartTime < second.EndTime && second.StartTime < first.EndTime;

    public static bool IsValid(DoctorLeave leave) => leave.EndDate > leave.StartDate;
}
