using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Administration;
using Hospital_Management_System.Data.Appointments;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Appointments;

public class AppointmentService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly AuthenticationStateProvider _authProvider;

    public AppointmentService(
        IDbContextFactory<ApplicationDbContext> factory,
        AuthenticationStateProvider authProvider)
    {
        _factory = factory;
        _authProvider = authProvider;
    }

    // ==========================================
    // DOCTOR DIRECTORY
    // ==========================================

    public async Task<List<Doctor>> GetDoctorsAsync(
        int? departmentId = null,
        int? specialtyId = null)
    {
        await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        var query = db.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Department)
            .Include(d => d.Specialties)
            .AsQueryable();

        if (departmentId.HasValue)
        {
            query = query.Where(d =>
                d.DepartmentId == departmentId.Value);
        }

        if (specialtyId.HasValue)
        {
            query = query.Where(d =>
                d.Specialties.Any(s =>
                    s.Id == specialtyId.Value));
        }

        return await query
            .OrderBy(d => d.User.FullName)
            .ToListAsync();
    }

    public async Task<List<Department>> GetDepartmentsAsync()
    {
        await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        return await db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync();
    }

    public async Task<List<Specialty>> GetSpecialtiesAsync()
    {
        await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        return await db.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    // ==========================================
    // AVAILABLE TIME SLOTS
    // ==========================================

    public async Task<List<AppointmentSlot>> GetAvailableSlotsAsync(
        int doctorId,
        DateTime date,
        int? patientId = null)
    {
        var user = await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        if (patientId.HasValue)
        {
            await EnsurePatientAccessAsync(
                db, user, patientId.Value);
        }

        var slots = new List<AppointmentSlot>();

        date = date.Date;

        if (date < HospitalNow().Date)
            return slots;

        var nextDay = date.AddDays(1);

        var schedules = await db.Availability
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.Day == date.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        var leaves = await db.DoctorLeaves
            .AsNoTracking()
            .Where(l =>
                l.DoctorId == doctorId &&
                l.StartDate < nextDay &&
                l.EndDate > date)
            .ToListAsync();

        var appointments = await db.Appointments
            .AsNoTracking()
            .Where(a =>
                (a.DoctorId == doctorId ||
                 (patientId.HasValue &&
                  a.PatientId == patientId.Value)) &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.NoShow &&
                a.StartTime < nextDay &&
                a.EndTime > date)
            .ToListAsync();

        foreach (var schedule in schedules)
        {
            if (schedule.SlotMinutes <= 0)
                continue;

            var start = date.Add(
                schedule.StartTime.ToTimeSpan());

            var workingEnd = date.Add(
                schedule.EndTime.ToTimeSpan());

            while (start.AddMinutes(schedule.SlotMinutes)
                   <= workingEnd)
            {
                var end = start.AddMinutes(
                    schedule.SlotMinutes);

                bool onLeave = leaves.Any(l =>
                    l.StartDate < end &&
                    l.EndDate > start);

                bool occupied = appointments.Any(a =>
                    a.StartTime < end &&
                    a.EndTime > start);

                if (start > HospitalNow() &&
                    !onLeave &&
                    !occupied)
                {
                    slots.Add(new AppointmentSlot
                    {
                        StartTime = start,
                        EndTime = end
                    });
                }

                start = end;
            }
        }

        return slots
            .DistinctBy(s => (s.StartTime, s.EndTime))
            .OrderBy(s => s.StartTime)
            .ToList();
    }

    // ==========================================
    // BOOK AN APPOINTMENT
    // ==========================================

    public async Task<Appointment> BookAsync(
        int patientId,
        int doctorId,
        DateTime startTime,
        DateTime endTime,
        string reason)
    {
        var user = await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        await EnsurePatientAccessAsync(
            db, user, patientId);

        reason = ValidateReason(reason);

        await ValidateBookingAsync(
            db,
            patientId,
            doctorId,
            startTime,
            endTime);

        var appointment = new Appointment
        {
            PatientId = patientId,
            DoctorId = doctorId,
            StartTime = startTime,
            EndTime = endTime,
            Reason = reason,
            Status = AppointmentStatus.Pending,
            CreatedByUserId = GetUserId(user),
            CreatedAt = DateTime.UtcNow
        };

        db.Appointments.Add(appointment);

        await db.SaveChangesAsync();

        await transaction.CommitAsync();

        return appointment;
    }

    // ==========================================
    // RETRIEVE APPOINTMENTS
    // ==========================================

    public async Task<List<Appointment>> GetAppointmentsAsync(
        AppointmentStatus? status = null,
        DateTime? date = null)
    {
        var user = await GetCurrentUserAsync();
        var userId = GetUserId(user);

        await using var db =
            await _factory.CreateDbContextAsync();

        var query = AppointmentQuery(db);

        if (IsStaff(user))
        {
            // Staff can manage all appointments.
        }
        else if (user.IsInRole("Doctor"))
        {
            query = query.Where(a =>
                a.Doctor.UserId == userId);
        }
        else if (user.IsInRole("Patient"))
        {
            query = query.Where(a =>
                a.Patient.UserId == userId);
        }
        else
        {
            throw new UnauthorizedAccessException(
                "Access denied.");
        }

        if (status.HasValue)
        {
            query = query.Where(a =>
                a.Status == status.Value);
        }

        if (date.HasValue)
        {
            var start = date.Value.Date;
            var end = start.AddDays(1);

            query = query.Where(a =>
                a.StartTime >= start &&
                a.StartTime < end);
        }

        return await query
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Appointment?> GetByIdAsync(int id)
    {
        var user = await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        var appointment = await AppointmentQuery(db)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
            return null;

        var userId = GetUserId(user);

        if (!IsStaff(user) &&
            !(user.IsInRole("Patient") &&
              appointment.Patient.UserId == userId) &&
            !(user.IsInRole("Doctor") &&
              appointment.Doctor.UserId == userId))
        {
            throw new UnauthorizedAccessException(
                "Access denied.");
        }

        return appointment;
    }

    // ==========================================
    // CONFIRM APPOINTMENT
    // ==========================================

    public async Task ConfirmAsync(int appointmentId)
    {
        var user = await GetCurrentUserAsync();

        EnsureStaff(user);

        await using var db =
            await _factory.CreateDbContextAsync();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var appointment = await db.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId)
            ?? throw new ValidationException(
                "Appointment not found.");

        if (appointment.Status != AppointmentStatus.Pending)
        {
            throw new ValidationException(
                "Only pending appointments can be confirmed.");
        }

        await ValidateBookingAsync(
            db,
            appointment.PatientId,
            appointment.DoctorId,
            appointment.StartTime,
            appointment.EndTime,
            appointment.Id);

        appointment.Status = AppointmentStatus.Confirmed;
        appointment.ConfirmedAt = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;

        AddNotification(
            db,
            appointment,
            "Appointment Confirmed",
            $"Your appointment on " +
            $"{appointment.StartTime:dd/MM/yyyy HH:mm} " +
            "has been confirmed.");

        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    // ==========================================
    // CANCEL APPOINTMENT
    // ==========================================

    public async Task CancelAsync(
        int appointmentId,
        string? reason = null)
    {
        var user = await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        var appointment = await db.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId)
            ?? throw new ValidationException(
                "Appointment not found.");

        await EnsurePatientAccessAsync(
            db, user, appointment.PatientId);

        if (appointment.Status != AppointmentStatus.Pending &&
            appointment.Status != AppointmentStatus.Confirmed)
        {
            throw new ValidationException(
                "This appointment cannot be cancelled.");
        }

        if (!IsStaff(user) &&
            appointment.StartTime <= HospitalNow())
        {
            throw new ValidationException(
                "A past appointment cannot be cancelled online.");
        }

        if (reason?.Length > 500)
        {
            throw new ValidationException(
                "Cancellation reason is too long.");
        }

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancellationReason = reason?.Trim();
        appointment.CancelledAt = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;

        AddNotification(
            db,
            appointment,
            "Appointment Cancelled",
            $"Your appointment on " +
            $"{appointment.StartTime:dd/MM/yyyy HH:mm} " +
            "has been cancelled.");

        await db.SaveChangesAsync();
    }

    // ==========================================
    // RESCHEDULE APPOINTMENT
    // ==========================================

    public async Task RescheduleAsync(
        int appointmentId,
        DateTime newStart,
        DateTime newEnd)
    {
        var user = await GetCurrentUserAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var appointment = await db.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId)
            ?? throw new ValidationException(
                "Appointment not found.");

        await EnsurePatientAccessAsync(
            db, user, appointment.PatientId);

        if (appointment.Status != AppointmentStatus.Pending &&
            appointment.Status != AppointmentStatus.Confirmed)
        {
            throw new ValidationException(
                "This appointment cannot be rescheduled.");
        }

        if (!IsStaff(user) &&
            appointment.StartTime <= HospitalNow())
        {
            throw new ValidationException(
                "A past appointment cannot be rescheduled online.");
        }

        await ValidateBookingAsync(
            db,
            appointment.PatientId,
            appointment.DoctorId,
            newStart,
            newEnd,
            appointment.Id);

        appointment.StartTime = newStart;
        appointment.EndTime = newEnd;
        appointment.Status = AppointmentStatus.Pending;
        appointment.ConfirmedAt = null;
        appointment.UpdatedAt = DateTime.UtcNow;

        AddNotification(
            db,
            appointment,
            "Appointment Rescheduled",
            $"Your appointment has been moved to " +
            $"{newStart:dd/MM/yyyy HH:mm}. " +
            "It is awaiting confirmation.");

        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    // ==========================================
    // MARK APPOINTMENT AS NO-SHOW
    // ==========================================

    public async Task MarkNoShowAsync(int appointmentId)
    {
        var user = await GetCurrentUserAsync();

        EnsureStaff(user);

        await using var db =
            await _factory.CreateDbContextAsync();

        var appointment = await db.Appointments
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId)
            ?? throw new ValidationException(
                "Appointment not found.");

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            throw new ValidationException(
                "Only confirmed appointments can be marked as no-show.");
        }

        if (appointment.EndTime > HospitalNow())
        {
            throw new ValidationException(
                "The appointment has not ended yet.");
        }

        appointment.Status = AppointmentStatus.NoShow;
        appointment.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
    }

    // ==========================================
    // BOOKING VALIDATION
    // ==========================================

    private static async Task ValidateBookingAsync(
    ApplicationDbContext db,
    int patientId,
    int doctorId,
    DateTime startTime,
    DateTime endTime,
    int? excludedAppointmentId = null)
    {
        AppointmentRules.ValidateTime(
            startTime,
            endTime,
            HospitalNow());

        if (!await db.Patients.AnyAsync(p =>
                p.Id == patientId))
        {
            throw new ValidationException(
                "Patient not found.");
        }

        if (!await db.Doctors.AnyAsync(d =>
                d.Id == doctorId))
        {
            throw new ValidationException(
                "Doctor not found.");
        }

        // Check doctor availability.

        var day = startTime.DayOfWeek;

        var schedules = await db.Availability
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.Day == day)
            .ToListAsync();

        AppointmentRules.ValidateAvailability(
            doctorId,
            startTime,
            endTime,
            schedules);

        // Check doctor leave.

        bool onLeave = await db.DoctorLeaves.AnyAsync(l =>
            l.DoctorId == doctorId &&
            l.StartDate < endTime &&
            l.EndDate > startTime);

        // Check overlapping appointments.

        var overlapping = db.Appointments.Where(a =>
            (!excludedAppointmentId.HasValue ||
             a.Id != excludedAppointmentId.Value) &&
            a.Status != AppointmentStatus.Cancelled &&
            a.Status != AppointmentStatus.NoShow &&
            a.StartTime < endTime &&
            a.EndTime > startTime);

        bool doctorOccupied = await overlapping.AnyAsync(a =>
            a.DoctorId == doctorId);

        bool patientOccupied = await overlapping.AnyAsync(a =>
            a.PatientId == patientId);

        AppointmentRules.ValidateConflicts(
            onLeave,
            doctorOccupied,
            patientOccupied);
    }
    

    // ==========================================
    // NOTIFICATION CREATION
    // ==========================================

    private static void AddNotification(
        ApplicationDbContext db,
        Appointment appointment,
        string title,
        string message)
    {
        // Walk-in patients may not have online accounts.

        if (string.IsNullOrWhiteSpace(
                appointment.Patient.UserId))
        {
            return;
        }

        db.Notifications.Add(new Notification
        {
            UserId = appointment.Patient.UserId,
            AppointmentId = appointment.Id,
            Title = title,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
    }

    // ==========================================
    // SECURITY AND HELPER METHODS
    // ==========================================

    private static IQueryable<Appointment> AppointmentQuery(
        ApplicationDbContext db)
    {
        return db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
                .ThenInclude(d => d.User)
            .Include(a => a.Doctor)
                .ThenInclude(d => d.Department);
    }

    private async Task<ClaimsPrincipal> GetCurrentUserAsync()
    {
        var state = await _authProvider
            .GetAuthenticationStateAsync();

        if (state.User.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException(
                "Authentication required.");
        }

        return state.User;
    }

    private static string GetUserId(ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException(
                "User account not found.");
    }

    private static bool IsStaff(ClaimsPrincipal user)
    {
        return user.IsInRole("Admin") ||
               user.IsInRole("Receptionist");
    }

    private static void EnsureStaff(ClaimsPrincipal user)
    {
        if (!IsStaff(user))
        {
            throw new UnauthorizedAccessException(
                "Access denied.");
        }
    }

    private static async Task EnsurePatientAccessAsync(
        ApplicationDbContext db,
        ClaimsPrincipal user,
        int patientId)
    {
        if (IsStaff(user))
            return;

        if (!user.IsInRole("Patient"))
        {
            throw new UnauthorizedAccessException(
                "Access denied.");
        }

        var userId = GetUserId(user);

        bool ownsRecord = await db.Patients.AnyAsync(p =>
            p.Id == patientId &&
            p.UserId == userId);

        if (!ownsRecord)
        {
            throw new UnauthorizedAccessException(
                "You can only manage your own appointments.");
        }
    }

    private static string ValidateReason(string reason)
    {
        reason = (reason ?? "").Trim();

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationException(
                "The appointment reason is required.");
        }

        if (reason.Length > 500)
        {
            throw new ValidationException(
                "The appointment reason cannot exceed 500 characters.");
        }

        return reason;
    }

    // Cameroon hospital local time (UTC+1).

    private static DateTime HospitalNow()
    {
        return DateTime.UtcNow.AddHours(1);
    }
}

// Represents an available appointment time slot.

public class AppointmentSlot
{
    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }
}