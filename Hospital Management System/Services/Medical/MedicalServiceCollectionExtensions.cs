using Hospital_Management_System.Services.Integration;

namespace Hospital_Management_System.Services.Medical;

public static class MedicalServiceCollectionExtensions
{
    public static IServiceCollection AddMedicalRecords(
        this IServiceCollection services)
    {
        services.AddScoped<LocalAppointmentGateway>();

        services.AddScoped<AppointmentGateway>();

        services.AddScoped<IAppointmentGateway,
            CombinedAppointmentGateway>();

        services.AddScoped<IBillingGateway,
            LocalBillingGateway>();

        services.AddScoped<IConsultationService,
            ConsultationService>();

        services.AddScoped<IPrescriptionService,
            PrescriptionService>();

        services.AddScoped<IMedicineService,
            MedicineService>();

        services.AddScoped<ILabTestService,
            LabTestService>();

        return services;
    }
}