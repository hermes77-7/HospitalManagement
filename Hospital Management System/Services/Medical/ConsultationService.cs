using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Medical;
using Hospital_Management_System.Services.Integration;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Medical;

public interface IConsultationService
{
    Task<PagedResult<ConsultationSummary>> SearchAsync(
        ConsultationQuery query,
        ClinicalActor actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AppointmentSnapshot>> GetWaitingAppointmentsAsync(
        ClinicalActor actor,
        CancellationToken cancellationToken = default);

    Task<ConsultationDetails?> GetAsync(int id, ClinicalActor actor, CancellationToken cancellationToken = default);

    Task<int> OpenFromAppointmentAsync(int appointmentId, ClinicalActor actor, CancellationToken cancellationToken = default);

    Task UpdateClinicalNotesAsync(
        int consultationId,
        ClinicalActor actor,
        ClinicalNotesUpdate update,
        CancellationToken cancellationToken = default);

    Task<BillingResult> CompleteAsync(int consultationId, ClinicalActor actor, CancellationToken cancellationToken = default);
}

public sealed class ConsultationService : IConsultationService
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentGateway _appointments;
    private readonly IBillingGateway _billing;
    private readonly ILogger<ConsultationService> _logger;

    public ConsultationService(
        ApplicationDbContext db,
        IAppointmentGateway appointments,
        IBillingGateway billing,
        ILogger<ConsultationService> logger)
    {
        _db = db;
        _appointments = appointments;
        _billing = billing;
        _logger = logger;
    }

    public async Task<PagedResult<ConsultationSummary>> SearchAsync(
        ConsultationQuery query,
        ClinicalActor actor,
        CancellationToken cancellationToken = default)
    {
        var records = Visible(actor, query.MineOnly);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            records = records.Where(consultation =>
                consultation.PatientName.Contains(term)
                || consultation.TreatingDoctorName.Contains(term)
                || consultation.Diagnosis.Contains(term)
                || consultation.AppointmentId.ToString() == term);
        }

        if (query.Status is not null)
            records = records.Where(consultation => consultation.Status == query.Status);

        records = query.Sort switch
        {
            "patient" => query.Descending
                ? records.OrderByDescending(consultation => consultation.PatientName)
                : records.OrderBy(consultation => consultation.PatientName),
            "status" => query.Descending
                ? records.OrderByDescending(consultation => consultation.Status)
                : records.OrderBy(consultation => consultation.Status),
            _ => query.Descending
                ? records.OrderByDescending(consultation => consultation.AppointmentAt)
                : records.OrderBy(consultation => consultation.AppointmentAt)
        };

        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var total = await records.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, totalPages);

        var items = await records
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(consultation => new ConsultationSummary(
                consultation.Id,
                consultation.AppointmentId,
                consultation.PatientName,
                consultation.TreatingDoctorName,
                consultation.AppointmentAt,
                consultation.Diagnosis,
                consultation.Status))
            .ToListAsync(cancellationToken);

        return new PagedResult<ConsultationSummary>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<AppointmentSnapshot>> GetWaitingAppointmentsAsync(
        ClinicalActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role != ClinicalRole.Doctor)
            return [];

        var waiting = await _appointments.GetConfirmedForDoctorAsync(actor.UserId, cancellationToken);
        if (waiting.Count == 0)
            return waiting;

        var ids = waiting.Select(appointment => appointment.AppointmentId).ToList();
        var linked = await _db.Consultations
            .AsNoTracking()
            .Where(consultation => ids.Contains(consultation.AppointmentId))
            .Select(consultation => consultation.AppointmentId)
            .ToListAsync(cancellationToken);

        return waiting.Where(appointment => !linked.Contains(appointment.AppointmentId)).ToList();
    }

    public async Task<ConsultationDetails?> GetAsync(int id, ClinicalActor actor, CancellationToken cancellationToken = default)
    {
        var consultation = await LoadAsync(id, tracking: false, cancellationToken);
        if (consultation is null)
            return null;

        ClinicalAuthorization.EnsureCanView(consultation, actor);
        var invoice = await _billing.FindInvoiceAsync(id, cancellationToken);
        return Map(consultation, invoice);
    }

    public async Task<int> OpenFromAppointmentAsync(
        int appointmentId,
        ClinicalActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role != ClinicalRole.Doctor)
            throw new ClinicalRuleException("Only a doctor can open a consultation.");

        var existing = await _db.Consultations
            .FirstOrDefaultAsync(consultation => consultation.AppointmentId == appointmentId, cancellationToken);
        if (existing is not null)
        {
            ClinicalAuthorization.EnsureCanView(existing, actor);
            return existing.Id;
        }

        var appointment = await _appointments.GetAsync(appointmentId, cancellationToken)
            ?? throw new ClinicalRuleException("That appointment could not be found.");

        if (!string.Equals(appointment.Status, "Confirmed", StringComparison.OrdinalIgnoreCase))
            throw new ClinicalRuleException("Only a confirmed appointment can be opened for consultation.");

        if (!string.Equals(appointment.DoctorUserId, actor.UserId, StringComparison.Ordinal))
            throw new ClinicalRuleException("Only the assigned doctor can open this appointment.");

        var consultation = new Consultation
        {
            AppointmentId = appointment.AppointmentId,
            PatientUserId = appointment.PatientUserId,
            PatientName = appointment.PatientName,
            TreatingDoctorUserId = appointment.DoctorUserId,
            TreatingDoctorName = appointment.DoctorName,
            AppointmentAt = appointment.ScheduledAt,
            Status = ConsultationStatus.InProgress,
            CreatedAt = DateTime.UtcNow
        };

        _db.Consultations.Add(consultation);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Opened consultation {ConsultationId} for appointment {AppointmentId}.",
            consultation.Id,
            appointment.AppointmentId);
        return consultation.Id;
    }

    public async Task UpdateClinicalNotesAsync(
        int consultationId,
        ClinicalActor actor,
        ClinicalNotesUpdate update,
        CancellationToken cancellationToken = default)
    {
        var consultation = await RequireAsync(consultationId, cancellationToken);
        ClinicalAuthorization.EnsureCanEdit(consultation, actor);

        var symptoms = update.Symptoms.Trim();
        var diagnosis = update.Diagnosis.Trim();
        var notes = update.Notes.Trim();
        EnsureLength(symptoms, 2000, "Symptoms");
        EnsureLength(diagnosis, 1000, "Diagnosis");
        EnsureLength(notes, 4000, "Notes");

        consultation.Symptoms = symptoms;
        consultation.Diagnosis = diagnosis;
        consultation.Notes = notes;
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Updated clinical notes for consultation {ConsultationId}.", consultationId);
    }

    public async Task<BillingResult> CompleteAsync(
        int consultationId,
        ClinicalActor actor,
        CancellationToken cancellationToken = default)
    {
        var consultation = await RequireAsync(consultationId, cancellationToken);
        if (!actor.IsTreatingDoctor(consultation.TreatingDoctorUserId))
            throw new ClinicalRuleException("Only the treating doctor can complete this consultation.");

        if (consultation.Status != ConsultationStatus.Completed)
        {
            if (string.IsNullOrWhiteSpace(consultation.Diagnosis))
                throw new ClinicalRuleException("A diagnosis is required before the consultation can be completed.");

            consultation.Status = ConsultationStatus.Completed;
            consultation.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        try
        {
            await _appointments.MarkCompletedAsync(consultation.AppointmentId, cancellationToken);
            var invoice = await _billing.EnsureInvoiceAsync(
                new ConsultationInvoiceRequest(
                    consultation.Id,
                    consultation.PatientUserId,
                    consultation.PatientName,
                    ClinicalPricing.BuildLines(consultation)),
                cancellationToken);

            _logger.LogInformation(
                "Ensured billing for consultation {ConsultationId}. Invoice {InvoiceId}.",
                consultation.Id,
                invoice.InvoiceId);
            return invoice;
        }
        catch (ClinicalRuleException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Partner update failed for consultation {ConsultationId}.", consultation.Id);
            throw;
        }
    }

    private IQueryable<Consultation> Visible(ClinicalActor actor, bool mineOnly)
    {
        IQueryable<Consultation> records = _db.Consultations.AsNoTracking();
        if (actor.Role == ClinicalRole.Patient)
            return records.Where(consultation => consultation.PatientUserId == actor.UserId);

        if (actor.Role == ClinicalRole.Doctor)
        {
            if (mineOnly)
                return records.Where(consultation => consultation.TreatingDoctorUserId == actor.UserId);
            return records;
        }

        if (actor.Role == ClinicalRole.Admin)
            return records;

        throw new ClinicalRuleException("You are not allowed to view clinical records.");
    }

    private async Task<Consultation> RequireAsync(int id, CancellationToken cancellationToken)
    {
        return await LoadAsync(id, tracking: true, cancellationToken)
            ?? throw new ClinicalRuleException("Consultation not found.");
    }

    private Task<Consultation?> LoadAsync(int id, bool tracking, CancellationToken cancellationToken)
    {
        IQueryable<Consultation> query = _db.Consultations
            .Include(consultation => consultation.Prescriptions)
            .ThenInclude(prescription => prescription.Items)
            .Include(consultation => consultation.LabTests);

        if (!tracking)
            query = query.AsNoTracking();

        return query.FirstOrDefaultAsync(consultation => consultation.Id == id, cancellationToken);
    }

    private static ConsultationDetails Map(Consultation consultation, BillingResult? invoice) =>
        new(
            consultation.Id,
            consultation.AppointmentId,
            consultation.PatientUserId,
            consultation.PatientName,
            consultation.TreatingDoctorUserId,
            consultation.TreatingDoctorName,
            consultation.AppointmentAt,
            consultation.Symptoms,
            consultation.Diagnosis,
            consultation.Notes,
            consultation.Status,
            consultation.CompletedAt,
            consultation.Prescriptions
                .OrderBy(prescription => prescription.IssuedAt)
                .Select(prescription => new PrescriptionDetails(
                    prescription.Id,
                    prescription.IssuedAt,
                    prescription.Items
                        .OrderBy(item => item.Id)
                        .Select(MapItem)
                        .ToList()))
                .ToList(),
            consultation.LabTests
                .OrderBy(test => test.RequestedAt)
                .Select(test => new LabTestDetails(
                    test.Id,
                    test.TestName,
                    test.Status,
                    test.Price,
                    test.Result,
                    test.ResultNotes,
                    test.RequestedAt,
                    test.ResultedAt))
                .ToList(),
            invoice);

    internal static PrescriptionItemDetails MapItem(PrescriptionItem item) =>
        new(item.Id, item.MedicineName, item.Dosage, item.Frequency, item.DurationDays, item.Quantity, item.UnitPrice);

    private static void EnsureLength(string value, int max, string field)
    {
        if (value.Length > max)
            throw new ClinicalRuleException($"{field} must be {max} characters or fewer.");
    }
}
