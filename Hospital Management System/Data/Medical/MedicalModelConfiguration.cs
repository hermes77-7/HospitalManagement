using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data.Medical;

internal static class MedicalModelConfiguration
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<Medicine>(entity =>
        {
            entity.Property(m => m.Name).HasMaxLength(120).IsRequired();
            entity.Property(m => m.Strength).HasMaxLength(60).IsRequired();
            entity.Property(m => m.Form).HasMaxLength(60).IsRequired();
            entity.Property(m => m.UnitPrice).HasPrecision(10, 2);
            entity.HasIndex(m => m.Name);
        });

        builder.Entity<Consultation>(entity =>
        {
            entity.Property(c => c.PatientUserId).HasMaxLength(450).IsRequired();
            entity.Property(c => c.PatientName).HasMaxLength(160).IsRequired();
            entity.Property(c => c.TreatingDoctorUserId).HasMaxLength(450).IsRequired();
            entity.Property(c => c.TreatingDoctorName).HasMaxLength(160).IsRequired();
            entity.Property(c => c.Symptoms).HasMaxLength(2000).IsRequired();
            entity.Property(c => c.Diagnosis).HasMaxLength(1000).IsRequired();
            entity.Property(c => c.Notes).HasMaxLength(4000).IsRequired();
            entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(c => c.AppointmentId).IsUnique();
            entity.HasIndex(c => c.PatientUserId);
            entity.HasIndex(c => c.TreatingDoctorUserId);
            entity.HasMany(c => c.Prescriptions)
                .WithOne(p => p.Consultation)
                .HasForeignKey(p => p.ConsultationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(c => c.LabTests)
                .WithOne(t => t.Consultation)
                .HasForeignKey(t => t.ConsultationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Prescription>(entity =>
        {
            entity.Property(p => p.Notes).HasMaxLength(1000).IsRequired();
            entity.HasMany(p => p.Items)
                .WithOne(i => i.Prescription)
                .HasForeignKey(i => i.PrescriptionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PrescriptionItem>(entity =>
        {
            entity.Property(i => i.MedicineName).HasMaxLength(200).IsRequired();
            entity.Property(i => i.Dosage).HasMaxLength(80).IsRequired();
            entity.Property(i => i.Frequency).HasMaxLength(80).IsRequired();
            entity.Property(i => i.UnitPrice).HasPrecision(10, 2);
            entity.HasOne(i => i.Medicine)
                .WithMany()
                .HasForeignKey(i => i.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<LabTest>(entity =>
        {
            entity.Property(t => t.TestName).HasMaxLength(120).IsRequired();
            entity.Property(t => t.Result).HasMaxLength(2000);
            entity.Property(t => t.ResultNotes).HasMaxLength(2000);
            entity.Property(t => t.Price).HasPrecision(10, 2);
            entity.Property(t => t.Status).HasConversion<string>().HasMaxLength(32);
        });

        builder.Entity<IntegrationAppointment>(entity =>
        {
            entity.ToTable("ClinicalAppointmentQueue");
            entity.Property(a => a.DemoKey).HasMaxLength(80);
            entity.Property(a => a.PatientUserId).HasMaxLength(450).IsRequired();
            entity.Property(a => a.PatientName).HasMaxLength(160).IsRequired();
            entity.Property(a => a.DoctorUserId).HasMaxLength(450).IsRequired();
            entity.Property(a => a.DoctorName).HasMaxLength(160).IsRequired();
            entity.Property(a => a.Status).HasMaxLength(32).IsRequired();
            entity.HasIndex(a => a.DoctorUserId);
        });

        builder.Entity<IntegrationInvoice>(entity =>
        {
            entity.ToTable("ClinicalInvoicePreview");
            entity.Property(i => i.PatientUserId).HasMaxLength(450).IsRequired();
            entity.Property(i => i.PatientName).HasMaxLength(160).IsRequired();
            entity.Property(i => i.Total).HasPrecision(12, 2);
            entity.HasIndex(i => i.ConsultationId).IsUnique();
            entity.HasMany(i => i.Lines)
                .WithOne(l => l.Invoice)
                .HasForeignKey(l => l.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<IntegrationInvoiceLine>(entity =>
        {
            entity.ToTable("ClinicalInvoicePreviewLine");
            entity.Property(l => l.Description).HasMaxLength(200).IsRequired();
            entity.Property(l => l.UnitPrice).HasPrecision(10, 2);
        });
    }
}
