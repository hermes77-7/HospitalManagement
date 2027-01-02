namespace Hospital_Management_System.Services.Integration;

public sealed class CombinedAppointmentGateway : IAppointmentGateway
{
    private const int RealAppointmentStartId = 1000000;

    private readonly AppointmentGateway _realGateway;
    private readonly LocalAppointmentGateway _legacyGateway;

    public CombinedAppointmentGateway(
        AppointmentGateway realGateway,
        LocalAppointmentGateway legacyGateway)
    {
        _realGateway = realGateway;
        _legacyGateway = legacyGateway;
    }

    public async Task<IReadOnlyList<AppointmentSnapshot>>
        GetConfirmedForDoctorAsync(
            string doctorUserId,
            CancellationToken cancellationToken = default)
    {
        var realAppointments =
            await _realGateway.GetConfirmedForDoctorAsync(
                doctorUserId, cancellationToken);

        var legacyAppointments =
            await _legacyGateway.GetConfirmedForDoctorAsync(
                doctorUserId, cancellationToken);

        return realAppointments
            .Concat(legacyAppointments)
            .OrderBy(a => a.ScheduledAt)
            .ToList();
    }

    public Task<AppointmentSnapshot?> GetAsync(
        int appointmentId,
        CancellationToken cancellationToken = default)
    {
        if (appointmentId >= RealAppointmentStartId)
        {
            return _realGateway.GetAsync(
                appointmentId, cancellationToken);
        }

        return _legacyGateway.GetAsync(
            appointmentId, cancellationToken);
    }

    public Task MarkCompletedAsync(
        int appointmentId,
        CancellationToken cancellationToken = default)
    {
        if (appointmentId >= RealAppointmentStartId)
        {
            return _realGateway.MarkCompletedAsync(
                appointmentId, cancellationToken);
        }

        return _legacyGateway.MarkCompletedAsync(
            appointmentId, cancellationToken);
    }
}