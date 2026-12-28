using Hospital_Management_System.Data.Medical;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Medicine> Medicines => Set<Medicine>();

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
    }
}
