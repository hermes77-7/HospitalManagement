using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Medical;
using Hospital_Management_System.Services.Integration;
using Hospital_Management_System.Services.Medical;
using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace HospitalManagement.Tests;

public class ClinicalRulesTests
{
    [Fact]
    public async Task Treating_doctor_can_edit_consultation_notes()
    {
        await using var db = CreateDb();
        var consultationId = await SeedConsultationAsync(db);
        var service = CreateConsultations(db);

        await service.UpdateClinicalNotesAsync(
            consultationId,
            TreatingDoctor(),
            new ClinicalNotesUpdate("Sore throat", "Viral pharyngitis", "Rest and fluids"));

        var saved = await db.Consultations.SingleAsync();
        Assert.Equal("Viral pharyngitis", saved.Diagnosis);
        Assert.Equal("Sore throat", saved.Symptoms);
    }

    [Fact]
    public async Task Another_doctor_cannot_edit_consultation_notes()
    {
        await using var db = CreateDb();
        var consultationId = await SeedConsultationAsync(db);
        var service = CreateConsultations(db);
        var otherDoctor = new ClinicalActor("doctor-2", "Dr. Noah Okonkwo", ClinicalRole.Doctor);

        var error = await Assert.ThrowsAsync<ClinicalRuleException>(() =>
            service.UpdateClinicalNotesAsync(
                consultationId,
                otherDoctor,
                new ClinicalNotesUpdate("Changed", "Changed", "Changed")));

        Assert.Contains("treating doctor", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("", (await db.Consultations.SingleAsync()).Diagnosis);
    }

    [Fact]
    public async Task Prescription_rejects_invalid_medicine_quantity()
    {
        await using var db = CreateDb();
        var consultationId = await SeedConsultationAsync(db);
        var medicineId = await SeedMedicineAsync(db);
        var service = new PrescriptionService(db, NullLogger<PrescriptionService>.Instance);

        var error = await Assert.ThrowsAsync<ClinicalRuleException>(() =>
            service.AddItemAsync(
                consultationId,
                TreatingDoctor(),
                new PrescriptionItemDraft(medicineId, "500 mg", "Twice daily", 7, 0)));

        Assert.Contains("quantity", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(db.PrescriptionItems);
    }

    [Fact]
    public async Task Prescription_rejects_invalid_duration()
    {
        await using var db = CreateDb();
        var consultationId = await SeedConsultationAsync(db);
        var medicineId = await SeedMedicineAsync(db);
        var service = new PrescriptionService(db, NullLogger<PrescriptionService>.Instance);

        var error = await Assert.ThrowsAsync<ClinicalRuleException>(() =>
            service.AddItemAsync(
                consultationId,
                TreatingDoctor(),
                new PrescriptionItemDraft(medicineId, "500 mg", "Twice daily", 0, 14)));

        Assert.Contains("duration", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(db.PrescriptionItems);
    }

    [Fact]
    public async Task Completing_consultation_bills_once_and_marks_appointment()
    {
        await using var db = CreateDb();
        var appointment = new IntegrationAppointment
        {
            PatientUserId = "patient-1",
            PatientName = "Jordan Lee",
            DoctorUserId = "doctor-1",
            DoctorName = "Dr. Amari Cole",
            ScheduledAt = DateTime.UtcNow,
            Status = "Confirmed"
        };
        db.IntegrationAppointments.Add(appointment);
        await db.SaveChangesAsync();

        var consultationId = await SeedConsultationAsync(db, appointment.Id);
        var medicineId = await SeedMedicineAsync(db);
        var prescriptions = new PrescriptionService(db, NullLogger<PrescriptionService>.Instance);
        await prescriptions.AddItemAsync(
            consultationId,
            TreatingDoctor(),
            new PrescriptionItemDraft(medicineId, "500 mg", "Twice daily", 7, 2));

        var labs = new LabTestService(db, NullLogger<LabTestService>.Instance);
        await labs.RequestAsync(consultationId, TreatingDoctor(), new LabRequestDraft("Full blood count", 25m));

        var consultations = CreateConsultations(db);
        await consultations.UpdateClinicalNotesAsync(
            consultationId,
            TreatingDoctor(),
            new ClinicalNotesUpdate("Fever", "Viral illness", ""));

        var first = await consultations.CompleteAsync(consultationId, TreatingDoctor());
        var second = await consultations.CompleteAsync(consultationId, TreatingDoctor());

        Assert.Equal(first.InvoiceId, second.InvoiceId);
        Assert.True(first.CreatedNow);
        Assert.False(second.CreatedNow);
        Assert.Equal(1, await db.IntegrationInvoices.CountAsync());
        Assert.Equal(100.80m, first.Total);
        Assert.Equal("Completed", (await db.IntegrationAppointments.SingleAsync()).Status);
    }

    private static ClinicalActor TreatingDoctor() =>
        new("doctor-1", "Dr. Amari Cole", ClinicalRole.Doctor);

    private static ConsultationService CreateConsultations(ApplicationDbContext db)
    {
        var appointments = new LocalAppointmentGateway(db, NullLogger<LocalAppointmentGateway>.Instance);
        var billing = new LocalBillingGateway(db, NullLogger<LocalBillingGateway>.Instance);
        return new ConsultationService(db, appointments, billing, NullLogger<ConsultationService>.Instance);
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<int> SeedConsultationAsync(ApplicationDbContext db, int appointmentId = 1)
    {
        var consultation = new Consultation
        {
            AppointmentId = appointmentId,
            PatientUserId = "patient-1",
            PatientName = "Jordan Lee",
            TreatingDoctorUserId = "doctor-1",
            TreatingDoctorName = "Dr. Amari Cole",
            AppointmentAt = DateTime.UtcNow,
            Status = ConsultationStatus.InProgress,
            CreatedAt = DateTime.UtcNow
        };
        db.Consultations.Add(consultation);
        await db.SaveChangesAsync();
        return consultation.Id;
    }

    private static async Task<int> SeedMedicineAsync(ApplicationDbContext db)
    {
        var medicine = new Medicine
        {
            Name = "Amoxicillin",
            Strength = "500 mg",
            Form = "Capsule",
            UnitPrice = 0.40m,
            IsActive = true
        };
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync();
        return medicine.Id;
    }
}
