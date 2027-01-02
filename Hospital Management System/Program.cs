using Hospital_Management_System.Components;
using Hospital_Management_System.Components.Account;
using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Administration;
using Hospital_Management_System.Services.Administration;
using Hospital_Management_System.Services.Medical;
using Hospital_Management_System.Services.Patients;
using Hospital_Management_System.Services.Appointments;
using Hospital_Management_System.Services.Notifications;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<IdentityRedirectManager>();

builder.Services.AddScoped<
    AuthenticationStateProvider,
    IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme =
        IdentityConstants.ApplicationScheme;

    options.DefaultSignInScheme =
        IdentityConstants.ExternalScheme;
})
.AddIdentityCookies();

builder.Services.AddAuthorization();

// Developer 3 services
builder.Services.AddMedicalRecords();

// Developer 1 services
builder.Services.AddScoped<AdminService>();

// Developer 2 services
builder.Services.AddScoped<PatientService>();
builder.Services.AddScoped<PatientAccountService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<NotificationService>();

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.Password.RequiredLength = 10;
    options.User.RequireUniqueEmail = true;

    options.Stores.SchemaVersion =
        IdentitySchemaVersions.Version3;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();

builder.Services.AddSingleton<
    IEmailSender<ApplicationUser>,
    IdentityNoOpEmailSender>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler(
        "/Error",
        createScopeForErrors: true);

    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute(
    "/not-found",
    createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

if (!EF.IsDesignTime)
{
    await using var scope =
        app.Services.CreateAsyncScope();

    if (app.Environment.IsDevelopment())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await db.Database.MigrateAsync();
    }

    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider,
        app.Configuration);

    if (app.Environment.IsDevelopment())
    {
        // Developer 3 demo data
        await MedicalDemoSeeder.SeedAsync(
            scope.ServiceProvider,
            app.Configuration);

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // Developer 1 demo data
        await DirectoryDemoSeeder.SeedAsync(db);

        // Developer 2 demo data
        await PatientAppointmentDemoSeeder.SeedAsync(db);
    }
}

app.Run();