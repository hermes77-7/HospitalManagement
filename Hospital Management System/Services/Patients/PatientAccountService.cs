using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Administration;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Patients;

public class PatientAccountService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly AuthenticationStateProvider _authProvider;

    public PatientAccountService(
        IDbContextFactory<ApplicationDbContext> factory,
        AuthenticationStateProvider authProvider)
    {
        _factory = factory;
        _authProvider = authProvider;
    }

    // Retrieve the connected patient's profile.

    public async Task<Patient?> GetMyProfileAsync()
    {
        var userId = await GetPatientUserIdAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        return await db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);
    }

    // Complete or update an online patient's profile.

    public async Task SaveMyProfileAsync(Patient profile)
    {
        var userId = await GetPatientUserIdAsync();

        ValidateProfile(profile);

        await using var db =
            await _factory.CreateDbContextAsync();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var account = await db.Users
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new ValidationException(
                "User account not found.");

        var patient = await db.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId);

        // Prevent duplicate medical records.

        bool duplicate = await db.Patients.AnyAsync(p =>
            p.UserId != userId &&
            p.FirstName == profile.FirstName &&
            p.LastName == profile.LastName &&
            p.DateOfBirth == profile.DateOfBirth);

        if (duplicate)
        {
            throw new ValidationException(
                "A matching patient record already exists. " +
                "Please contact reception to link your account.");
        }

        if (patient is null)
        {
            patient = new Patient
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            db.Patients.Add(patient);
        }

        patient.FirstName = profile.FirstName;
        patient.LastName = profile.LastName;
        patient.DateOfBirth = profile.DateOfBirth;
        patient.Gender = profile.Gender;
        patient.PhoneNumber = profile.PhoneNumber;
        patient.Email = account.Email;
        patient.Address = profile.Address;

        patient.EmergencyContactName =
            profile.EmergencyContactName;

        patient.EmergencyContactPhone =
            profile.EmergencyContactPhone;

        patient.EmergencyContactRelationship =
            profile.EmergencyContactRelationship;

        patient.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    // Link an existing walk-in patient to an online account.
    // Only authorised administrative staff can perform this action.

    public async Task LinkAccountAsync(
        int patientId,
        string email)
    {
        var state = await _authProvider
            .GetAuthenticationStateAsync();

        var user = state.User;

        if (user.Identity?.IsAuthenticated != true ||
            !(user.IsInRole("Admin") ||
              user.IsInRole("Receptionist")))
        {
            throw new UnauthorizedAccessException(
                "Access denied.");
        }

        email = (email ?? "").Trim();

        if (!new EmailAddressAttribute().IsValid(email) ||
            string.IsNullOrWhiteSpace(email))
        {
            throw new ValidationException(
                "Enter a valid email address.");
        }

        await using var db =
            await _factory.CreateDbContextAsync();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var patient = await db.Patients
            .FirstOrDefaultAsync(p => p.Id == patientId)
            ?? throw new ValidationException(
                "Patient not found.");

        if (!string.IsNullOrWhiteSpace(patient.UserId))
        {
            throw new ValidationException(
                "This patient already has a linked account.");
        }

        var normalizedEmail = email.ToUpperInvariant();

        var account = await db.Users
            .FirstOrDefaultAsync(u =>
                u.NormalizedEmail == normalizedEmail)
            ?? throw new ValidationException(
                "No account was found with this email.");

        if (!account.EmailConfirmed)
        {
            throw new ValidationException(
                "The account email must be confirmed first.");
        }

        bool isPatientAccount = await (
            from userRole in db.UserRoles
            join role in db.Roles
                on userRole.RoleId equals role.Id
            where userRole.UserId == account.Id &&
                  role.NormalizedName == "PATIENT"
            select userRole
        ).AnyAsync();

        if (!isPatientAccount)
        {
            throw new ValidationException(
                "The selected account is not a patient account.");
        }

        var existingProfile = await db.Patients
            .FirstOrDefaultAsync(p =>
                p.UserId == account.Id);

        if (existingProfile is not null)
        {
            throw new ValidationException(
                "This account already has a patient record. " +
                "An authorised record reconciliation is required.");
        }

        patient.UserId = account.Id;
        patient.Email = account.Email;
        patient.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    private async Task<string> GetPatientUserIdAsync()
    {
        var state = await _authProvider
            .GetAuthenticationStateAsync();

        var user = state.User;

        if (user.Identity?.IsAuthenticated != true ||
            !user.IsInRole("Patient"))
        {
            throw new UnauthorizedAccessException(
                "Patient access required.");
        }

        return user.FindFirstValue(
            ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException(
                "User account not found.");
    }

    private static void ValidateProfile(Patient profile)
    {
        profile.FirstName =
            (profile.FirstName ?? "").Trim();

        profile.LastName =
            (profile.LastName ?? "").Trim();

        profile.Email = null;

        profile.PhoneNumber =
            NormalizeOptional(profile.PhoneNumber);

        profile.EmergencyContactPhone =
            NormalizeOptional(
                profile.EmergencyContactPhone);

        Validator.ValidateObject(
            profile,
            new ValidationContext(profile),
            validateAllProperties: true);

        if (!profile.DateOfBirth.HasValue)
        {
            throw new ValidationException(
                "Date of birth is required.");
        }

        if (profile.DateOfBirth.Value >
            DateOnly.FromDateTime(
                DateTime.UtcNow.AddHours(1)))
        {
            throw new ValidationException(
                "Date of birth cannot be in the future.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}