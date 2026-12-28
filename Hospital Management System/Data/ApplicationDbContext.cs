using Hospital_Management_System.Data.Medical;
using Hospital_Management_System.Data.Administration;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Availability> Availability => Set<Availability>();
    public DbSet<DoctorLeave> DoctorLeaves => Set<DoctorLeave>();
    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Consultation> Consultations => Set<Consultation>();

    public DbSet<Prescription> Prescriptions => Set<Prescription>();

    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();

    public DbSet<LabTest> LabTests => Set<LabTest>();

    public DbSet<IntegrationAppointment> IntegrationAppointments => Set<IntegrationAppointment>();

    public DbSet<IntegrationInvoice> IntegrationInvoices => Set<IntegrationInvoice>();

    public DbSet<IntegrationInvoiceLine> IntegrationInvoiceLines => Set<IntegrationInvoiceLine>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        MedicalModelConfiguration.Configure(builder);
        builder.Entity<Doctor>().HasOne(d => d.Department).WithMany().OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Doctor>().HasOne(d => d.User).WithOne().HasForeignKey<Doctor>(d => d.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Patient>().HasOne(p => p.User).WithOne().HasForeignKey<Patient>(p => p.UserId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Availability>().HasIndex(a => new { a.DoctorId, a.Day, a.StartTime });
        builder.Entity<Availability>().ToTable(t => t.HasCheckConstraint("CK_Availability_Time", "[EndTime] > [StartTime] AND [SlotMinutes] BETWEEN 1 AND 720"));
        builder.Entity<DoctorLeave>().ToTable(t => t.HasCheckConstraint("CK_DoctorLeave_Dates", "[EndDate] > [StartDate]"));
    }
}
