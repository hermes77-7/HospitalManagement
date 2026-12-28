using System.Security.Claims;
using Hospital_Management_System.Data.Medical;
using Hospital_Management_System.Services.Integration;

namespace Hospital_Management_System.Services.Medical;

public enum ClinicalRole
{
    Other,
    Patient,
    Receptionist,
    Doctor,
    Admin
}

public sealed record ClinicalActor(string UserId, string DisplayName, ClinicalRole Role)
{
    public static ClinicalActor From(ClaimsPrincipal user)
    {
        var id = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
        var name = user.Identity?.Name ?? "User";
        var role = user.IsInRole("Admin") ? ClinicalRole.Admin
            : user.IsInRole("Doctor") ? ClinicalRole.Doctor
            : user.IsInRole("Receptionist") ? ClinicalRole.Receptionist
            : user.IsInRole("Patient") ? ClinicalRole.Patient
            : ClinicalRole.Other;
        return new ClinicalActor(id, name, role);
    }

    public bool IsTreatingDoctor(string treatingDoctorUserId) =>
        Role == ClinicalRole.Doctor
        && string.Equals(UserId, treatingDoctorUserId, StringComparison.Ordinal);
}

public sealed class ClinicalRuleException : Exception
{
    public ClinicalRuleException(string message) : base(message)
    {
    }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));
}

public sealed record ConsultationQuery(
    string? Search,
    ConsultationStatus? Status,
    string Sort,
    bool Descending,
    bool MineOnly,
    int Page,
    int PageSize);

public sealed record ClinicalNotesUpdate(string Symptoms, string Diagnosis, string Notes);

public sealed record ConsultationSummary(
    int Id,
    int AppointmentId,
    string PatientName,
    string DoctorName,
    DateTime AppointmentAt,
    string Diagnosis,
    ConsultationStatus Status);

public sealed record PrescriptionItemDetails(
    int Id,
    string MedicineName,
    string Dosage,
    string Frequency,
    int DurationDays,
    int Quantity,
    decimal UnitPrice);

public sealed record PrescriptionDetails(
    int Id,
    DateTime IssuedAt,
    IReadOnlyList<PrescriptionItemDetails> Items);

public sealed record LabTestDetails(
    int Id,
    string TestName,
    LabTestStatus Status,
    decimal Price,
    string? Result,
    string? ResultNotes,
    DateTime RequestedAt,
    DateTime? ResultedAt);

public sealed record ConsultationDetails(
    int Id,
    int AppointmentId,
    string PatientUserId,
    string PatientName,
    string TreatingDoctorUserId,
    string TreatingDoctorName,
    DateTime AppointmentAt,
    string Symptoms,
    string Diagnosis,
    string Notes,
    ConsultationStatus Status,
    DateTime? CompletedAt,
    IReadOnlyList<PrescriptionDetails> Prescriptions,
    IReadOnlyList<LabTestDetails> LabTests,
    BillingResult? Invoice);

public sealed record PrescriptionItemDraft(
    int MedicineId,
    string Dosage,
    string Frequency,
    int DurationDays,
    int Quantity);

public sealed record PrescriptionPrintModel(
    int PrescriptionId,
    int ConsultationId,
    string PatientUserId,
    string PatientName,
    string DoctorName,
    DateTime IssuedAt,
    IReadOnlyList<PrescriptionItemDetails> Items);

public sealed class MedicineDraft
{
    public MedicineDraft(int id, string name, string strength, string form, decimal unitPrice, bool isActive)
    {
        Id = id;
        Name = name;
        Strength = strength;
        Form = form;
        UnitPrice = unitPrice;
        IsActive = isActive;
    }

    public int Id { get; set; }
    public string Name { get; set; }
    public string Strength { get; set; }
    public string Form { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; }
}

public sealed record MedicineSummary(
    int Id,
    string Name,
    string Strength,
    string Form,
    decimal UnitPrice,
    bool IsActive);

public sealed record MedicineQuery(string? Search, bool ActiveOnly, int Page, int PageSize);

public sealed record LabRequestDraft(string TestName, decimal Price);

public sealed record LabResultUpdate(LabTestStatus Status, string? Result, string? ResultNotes);

public sealed record LabWorklistItem(
    int Id,
    int ConsultationId,
    string PatientName,
    string DoctorName,
    string TestName,
    LabTestStatus Status,
    decimal Price,
    string? Result,
    DateTime RequestedAt);

public sealed record LabQuery(string? Search, LabTestStatus? Status, int Page, int PageSize);
