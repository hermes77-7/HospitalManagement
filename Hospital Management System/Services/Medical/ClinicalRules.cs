using Hospital_Management_System.Data.Medical;

namespace Hospital_Management_System.Services.Medical;

public static class ClinicalAuthorization
{
    public static void EnsureCanView(Consultation consultation, ClinicalActor actor)
    {
        if (actor.Role is ClinicalRole.Admin or ClinicalRole.Doctor)
            return;

        if (actor.Role == ClinicalRole.Patient
            && string.Equals(actor.UserId, consultation.PatientUserId, StringComparison.Ordinal))
            return;

        throw new ClinicalRuleException("You are not allowed to view this clinical record.");
    }

    public static void EnsureCanEdit(Consultation consultation, ClinicalActor actor)
    {
        if (consultation.Status == ConsultationStatus.Completed)
            throw new ClinicalRuleException("This consultation is completed and can no longer be edited.");

        if (!actor.IsTreatingDoctor(consultation.TreatingDoctorUserId))
            throw new ClinicalRuleException("Only the treating doctor can edit this consultation.");
    }
}

public static class PrescriptionRules
{
    public const int MinQuantity = 1;
    public const int MaxQuantity = 500;
    public const int MinDurationDays = 1;
    public const int MaxDurationDays = 90;

    public static void ValidateItem(int quantity, int durationDays)
    {
        if (quantity < MinQuantity || quantity > MaxQuantity)
        {
            throw new ClinicalRuleException(
                $"Medicine quantity must be between {MinQuantity} and {MaxQuantity}.");
        }

        if (durationDays < MinDurationDays || durationDays > MaxDurationDays)
        {
            throw new ClinicalRuleException(
                $"Prescription duration must be between {MinDurationDays} and {MaxDurationDays} days.");
        }
    }
}

public static class ClinicalPricing
{
    public const decimal ConsultationFee = 75m;

    public static IReadOnlyList<Integration.InvoiceLine> BuildLines(Consultation consultation)
    {
        var lines = new List<Integration.InvoiceLine>
        {
            new("Consultation", ConsultationFee, 1)
        };

        foreach (var item in consultation.Prescriptions.SelectMany(prescription => prescription.Items))
            lines.Add(new Integration.InvoiceLine(item.MedicineName, item.UnitPrice, item.Quantity));

        foreach (var test in consultation.LabTests)
        {
            if (test.Status == LabTestStatus.Cancelled)
                continue;

            lines.Add(new Integration.InvoiceLine(test.TestName, test.Price, 1));
        }

        return lines;
    }
}
