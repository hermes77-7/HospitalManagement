using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Appointments;
using Hospital_Management_System.Services.Medical;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Integration;

public sealed class AppointmentGateway : IAppointmentGateway
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<AppointmentGateway> _logger;

    public AppointmentGateway(
        ApplicationDbContext db,
        ILogger<AppointmentGateway> logger)
    {
        _db = db;
        _logger = logger;
    }

    // Retrieve confirmed appointments assigned to a doctor.

    public async Task<IReadOnlyList<AppointmentSnapshot>>
        GetConfirmedForDoctorAsync(
            string doctorUserId,
            CancellationToken cancellationToken = default)
    {
        var rows = await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
                .ThenInclude(d => d.User)
            .Where(a =>
                a.Doctor.UserId == doctorUserId &&
                a.Status == AppointmentStatus.Confirmed &&
                a.Patient.UserId != null &&
                a.Patient.UserId != "")
            .OrderBy(a => a.StartTime)
            .ToListAsync(cancellationToken);

        return rows.Select(ToSnapshot).ToList();
    }

    // Retrieve an appointment for the clinical module.

    public async Task<AppointmentSnapshot?> GetAsync(
        int appointmentId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
                .ThenInclude(d => d.User)
            .FirstOrDefaultAsync(
                a => a.Id == appointmentId,
                cancellationToken);

        if (appointment is null)
            return null;

        if (string.IsNullOrWhiteSpace(
            appointment.Patient.UserId))
        {
            throw new ClinicalRuleException(
                "The patient record must be linked to an " +
                "account before starting a consultation.");
        }

        return ToSnapshot(appointment);
    }

    // Mark an appointment completed after consultation.

    public async Task MarkCompletedAsync(
        int appointmentId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments
            .FirstOrDefaultAsync(
                a => a.Id == appointmentId,
                cancellationToken);

        if (appointment is null)
        {
            throw new ClinicalRuleException(
                "Appointment not found.");
        }

        // Prevent duplicate completion.

        if (appointment.Status ==
            AppointmentStatus.Completed)
        {
            return;
        }

        if (appointment.Status !=
            AppointmentStatus.Confirmed)
        {
            throw new ClinicalRuleException(
                "Only a confirmed appointment can " +
                "be marked completed.");
        }

        appointment.Status =
            AppointmentStatus.Completed;

        appointment.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Appointment {AppointmentId} marked completed.",
            appointmentId);
    }

    // Convert our appointment entity into Developer 3's contract.

    private static AppointmentSnapshot ToSnapshot(
        Appointment appointment)
    {
        return new AppointmentSnapshot(
            appointment.Id,

            appointment.Patient.UserId!,

            $"{appointment.Patient.FirstName} " +
            $"{appointment.Patient.LastName}",

            appointment.Doctor.UserId,

            appointment.Doctor.User.FullName
                ?? appointment.Doctor.User.UserName
                ?? "Doctor",

            appointment.StartTime,

            appointment.Status.ToString()
        );
    }
}