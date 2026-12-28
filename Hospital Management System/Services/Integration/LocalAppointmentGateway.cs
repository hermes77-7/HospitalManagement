using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Medical;
using Hospital_Management_System.Services.Medical;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Integration;

public sealed class LocalAppointmentGateway : IAppointmentGateway
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<LocalAppointmentGateway> _logger;

    public LocalAppointmentGateway(ApplicationDbContext db, ILogger<LocalAppointmentGateway> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AppointmentSnapshot>> GetConfirmedForDoctorAsync(
        string doctorUserId,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.IntegrationAppointments
            .AsNoTracking()
            .Where(appointment => appointment.DoctorUserId == doctorUserId && appointment.Status == "Confirmed")
            .OrderBy(appointment => appointment.ScheduledAt)
            .ToListAsync(cancellationToken);

        return rows.Select(ToSnapshot).ToList();
    }

    public async Task<AppointmentSnapshot?> GetAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var row = await _db.IntegrationAppointments
            .AsNoTracking()
            .FirstOrDefaultAsync(appointment => appointment.Id == appointmentId, cancellationToken);

        return row is null ? null : ToSnapshot(row);
    }

    public async Task MarkCompletedAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var row = await _db.IntegrationAppointments
            .FirstOrDefaultAsync(appointment => appointment.Id == appointmentId, cancellationToken);

        if (row is null)
        {
            _logger.LogWarning(
                "Appointment {AppointmentId} is not in the local appointment stand-in. Completion was left for Developer 2.",
                appointmentId);
            return;
        }

        if (string.Equals(row.Status, "Completed", StringComparison.OrdinalIgnoreCase))
            return;

        if (!string.Equals(row.Status, "Confirmed", StringComparison.OrdinalIgnoreCase))
            throw new ClinicalRuleException("Only a confirmed appointment can be marked completed.");

        row.Status = "Completed";
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Marked appointment {AppointmentId} completed.", appointmentId);
    }

    private static AppointmentSnapshot ToSnapshot(IntegrationAppointment appointment) =>
        new(
            appointment.Id,
            appointment.PatientUserId,
            appointment.PatientName,
            appointment.DoctorUserId,
            appointment.DoctorName,
            appointment.ScheduledAt,
            appointment.Status);
}
