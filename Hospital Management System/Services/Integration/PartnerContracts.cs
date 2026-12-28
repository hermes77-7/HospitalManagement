namespace Hospital_Management_System.Services.Integration;

public sealed record AppointmentSnapshot(
    int AppointmentId,
    string PatientUserId,
    string PatientName,
    string DoctorUserId,
    string DoctorName,
    DateTime ScheduledAt,
    string Status);

/// <summary>
/// Developer 2's appointment workflow. The local implementation is a stand-in.
/// </summary>
public interface IAppointmentGateway
{
    Task<IReadOnlyList<AppointmentSnapshot>> GetConfirmedForDoctorAsync(string doctorUserId, CancellationToken cancellationToken = default);

    Task<AppointmentSnapshot?> GetAsync(int appointmentId, CancellationToken cancellationToken = default);

    Task MarkCompletedAsync(int appointmentId, CancellationToken cancellationToken = default);
}

public sealed record InvoiceLine(string Description, decimal UnitPrice, int Quantity)
{
    public decimal LineTotal => UnitPrice * Quantity;
}

public sealed record ConsultationInvoiceRequest(
    int ConsultationId,
    string PatientUserId,
    string PatientName,
    IReadOnlyList<InvoiceLine> Lines);

public sealed record BillingResult(int InvoiceId, decimal Total, bool CreatedNow, IReadOnlyList<InvoiceLine> Lines);

/// <summary>
/// Developer 4's invoicing workflow. Completion must create at most one invoice per consultation.
/// </summary>
public interface IBillingGateway
{
    Task<BillingResult> EnsureInvoiceAsync(ConsultationInvoiceRequest request, CancellationToken cancellationToken = default);

    Task<BillingResult?> FindInvoiceAsync(int consultationId, CancellationToken cancellationToken = default);
}
