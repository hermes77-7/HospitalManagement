using Hospital_Management_System.Services.Integration;

namespace Hospital_Management_System.Services.Medical;

public static class MedicalServiceCollectionExtensions
{
    public static IServiceCollection AddMedicalRecords(this IServiceCollection services)
    {
        // Swap these two registrations when Developer 2 and Developer 4 merge their modules.
        services.AddScoped<IAppointmentGateway, LocalAppointmentGateway>();
        services.AddScoped<IBillingGateway, LocalBillingGateway>();
        services.AddScoped<IConsultationService, ConsultationService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        services.AddScoped<IMedicineService, MedicineService>();
        services.AddScoped<ILabTestService, LabTestService>();
        return services;
    }
}
