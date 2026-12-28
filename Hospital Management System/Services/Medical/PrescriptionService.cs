using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Medical;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Medical;

public interface IPrescriptionService
{
    Task<int> AddItemAsync(
        int consultationId,
        ClinicalActor actor,
        PrescriptionItemDraft draft,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PrescriptionPrintModel>> ListAsync(
        ClinicalActor actor,
        string? search,
        CancellationToken cancellationToken = default);

    Task<PrescriptionPrintModel> GetPrintAsync(
        int prescriptionId,
        ClinicalActor actor,
        CancellationToken cancellationToken = default);
}

public sealed class PrescriptionService : IPrescriptionService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<PrescriptionService> _logger;

    public PrescriptionService(ApplicationDbContext db, ILogger<PrescriptionService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<int> AddItemAsync(
        int consultationId,
        ClinicalActor actor,
        PrescriptionItemDraft draft,
        CancellationToken cancellationToken = default)
    {
        var consultation = await _db.Consultations
            .Include(row => row.Prescriptions)
            .FirstOrDefaultAsync(row => row.Id == consultationId, cancellationToken)
            ?? throw new ClinicalRuleException("Consultation not found.");

        ClinicalAuthorization.EnsureCanEdit(consultation, actor);
        PrescriptionRules.ValidateItem(draft.Quantity, draft.DurationDays);

        var dosage = draft.Dosage.Trim();
        var frequency = draft.Frequency.Trim();
        if (dosage.Length == 0 || frequency.Length == 0)
            throw new ClinicalRuleException("Dosage and frequency are required.");
        if (dosage.Length > 80 || frequency.Length > 80)
            throw new ClinicalRuleException("Dosage and frequency must be 80 characters or fewer.");

        var medicine = await _db.Medicines
            .FirstOrDefaultAsync(row => row.Id == draft.MedicineId && row.IsActive, cancellationToken)
            ?? throw new ClinicalRuleException("Select an active medicine.");

        var prescription = consultation.Prescriptions.OrderByDescending(row => row.IssuedAt).FirstOrDefault();
        if (prescription is null)
        {
            prescription = new Prescription
            {
                ConsultationId = consultation.Id,
                IssuedAt = DateTime.UtcNow
            };
            _db.Prescriptions.Add(prescription);
        }

        prescription.Items.Add(new PrescriptionItem
        {
            MedicineId = medicine.Id,
            MedicineName = $"{medicine.Name} {medicine.Strength}".Trim(),
            Dosage = dosage,
            Frequency = frequency,
            DurationDays = draft.DurationDays,
            Quantity = draft.Quantity,
            UnitPrice = medicine.UnitPrice
        });

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Added a prescription item to consultation {ConsultationId}.",
            consultationId);
        return prescription.Id;
    }

    public async Task<IReadOnlyList<PrescriptionPrintModel>> ListAsync(
        ClinicalActor actor,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var records = Visible(actor);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            records = records.Where(prescription =>
                prescription.Consultation.PatientName.Contains(term)
                || prescription.Consultation.TreatingDoctorName.Contains(term));
        }

        var rows = await records
            .OrderByDescending(prescription => prescription.IssuedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        return rows.Select(Map).ToList();
    }

    public async Task<PrescriptionPrintModel> GetPrintAsync(
        int prescriptionId,
        ClinicalActor actor,
        CancellationToken cancellationToken = default)
    {
        var prescription = await _db.Prescriptions
            .AsNoTracking()
            .Include(row => row.Consultation)
            .Include(row => row.Items)
            .FirstOrDefaultAsync(row => row.Id == prescriptionId, cancellationToken)
            ?? throw new ClinicalRuleException("Prescription not found.");

        ClinicalAuthorization.EnsureCanView(prescription.Consultation, actor);
        return Map(prescription);
    }

    private IQueryable<Prescription> Visible(ClinicalActor actor)
    {
        IQueryable<Prescription> records = _db.Prescriptions
            .AsNoTracking()
            .Include(prescription => prescription.Consultation)
            .Include(prescription => prescription.Items);

        if (actor.Role == ClinicalRole.Patient)
        {
            return records.Where(prescription => prescription.Consultation.PatientUserId == actor.UserId);
        }

        if (actor.Role == ClinicalRole.Doctor)
        {
            return records.Where(prescription => prescription.Consultation.TreatingDoctorUserId == actor.UserId);
        }

        if (actor.Role == ClinicalRole.Admin)
            return records;

        throw new ClinicalRuleException("You are not allowed to view prescriptions.");
    }

    private static PrescriptionPrintModel Map(Prescription prescription) =>
        new(
            prescription.Id,
            prescription.ConsultationId,
            prescription.Consultation.PatientUserId,
            prescription.Consultation.PatientName,
            prescription.Consultation.TreatingDoctorName,
            prescription.IssuedAt,
            prescription.Items
                .OrderBy(item => item.Id)
                .Select(ConsultationService.MapItem)
                .ToList());
}
