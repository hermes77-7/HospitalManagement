using Hospital_Management_System.Data.Medical;
using Hospital_Management_System.Data.Administration;
using Hospital_Management_System.Data.Appointments;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    // Developer 1 - Administration

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Specialty> Specialties => Set<Specialty>();

    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<Availability> Availability => Set<Availability>();

    public DbSet<DoctorLeave> DoctorLeaves => Set<DoctorLeave>();

    // Developer 2 - Patients and Appointments

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<Notification> Notifications => Set<Notification>();

    // Developer 3 - Medical Records

    public DbSet<Medicine> Medicines => Set<Medicine>();

    public DbSet<Consultation> Consultations => Set<Consultation>();

    public DbSet<Prescription> Prescriptions => Set<Prescription>();

    public DbSet<PrescriptionItem> PrescriptionItems
        => Set<PrescriptionItem>();

    public DbSet<LabTest> LabTests => Set<LabTest>();

    // Existing integration entities

    public DbSet<IntegrationAppointment> IntegrationAppointments
        => Set<IntegrationAppointment>();

    public DbSet<IntegrationInvoice> IntegrationInvoices
        => Set<IntegrationInvoice>();

    public DbSet<IntegrationInvoiceLine> IntegrationInvoiceLines
        => Set<IntegrationInvoiceLine>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Existing medical configuration

        MedicalModelConfiguration.Configure(builder);

        // ==========================================
        // DEVELOPER 1 - ADMINISTRATION
        // ==========================================

        builder.Entity<Doctor>()
            .HasOne(d => d.Department)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Doctor>()
            .HasOne(d => d.User)
            .WithOne()
            .HasForeignKey<Doctor>(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Availability>()
            .HasIndex(a => new
            {
                a.DoctorId,
                a.Day,
                a.StartTime
            });

        builder.Entity<Availability>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Availability_Time",
                "[EndTime] > [StartTime] AND " +
                "[SlotMinutes] BETWEEN 1 AND 720"));

        builder.Entity<DoctorLeave>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_DoctorLeave_Dates",
                "[EndDate] > [StartDate]"));

        // ==========================================
        // DEVELOPER 2 - PATIENT MANAGEMENT
        // ==========================================

        builder.Entity<Patient>()
            .HasOne(p => p.User)
            .WithOne()
            .HasForeignKey<Patient>(p => p.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // ==========================================
        // DEVELOPER 2 - APPOINTMENT MANAGEMENT
        // ==========================================

        builder.Entity<Appointment>(entity =>
        {
            entity.ToTable("Appointments", table =>
            {
                table.HasCheckConstraint(
                    "CK_Appointment_Time",
                    "[EndTime] > [StartTime]");

                table.HasCheckConstraint(
                    "CK_Appointment_Status",
                    "[Status] BETWEEN 0 AND 4");
            });

            // Patient - Appointment relationship

            entity.HasOne(a => a.Patient)
                .WithMany()
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor - Appointment relationship

            entity.HasOne(a => a.Doctor)
                .WithMany()
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor appointment search index

            entity.HasIndex(a => new
            {
                a.DoctorId,
                a.StartTime
            });

            // Patient appointment search index

            entity.HasIndex(a => new
            {
                a.PatientId,
                a.StartTime
            });

            entity.HasIndex(a => a.Status);

            // Optimistic concurrency protection
            entity.Property(a => a.Id)
       .UseIdentityColumn(seed: 1000000, increment: 1);
            entity.Property(a => a.RowVersion)
                .IsRowVersion();
        });

        // ==========================================
        // DEVELOPER 2 - NOTIFICATION MANAGEMENT
        // ==========================================

        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");

            // User - Notification relationship

            entity.HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment - Notification relationship

            entity.HasOne(n => n.Appointment)
                .WithMany(a => a.Notifications)
                .HasForeignKey(n => n.AppointmentId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(n => new
            {
                n.UserId,
                n.IsRead
            });
        });
    }
}