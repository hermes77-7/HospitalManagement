using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Administration;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Patients;

public class PatientService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;

    private readonly AuthenticationStateProvider _authProvider;

    public PatientService(
        IDbContextFactory<ApplicationDbContext> factory,
        AuthenticationStateProvider authProvider)
    {
        _factory = factory;
        _authProvider = authProvider;
    }

    // Get patients with search and pagination
    public async Task<List<Patient>> GetPatientsAsync(
        string? search = null,
        int page = 1,
        int pageSize = 10)
    {
        await EnsureStaffAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        var query = db.Patients
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            if (search.StartsWith(
                "PAT-", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(search[4..], out var patientId))
                {
                    search = patientId.ToString();
                }
            }

            query = query.Where(p =>
                p.FirstName.Contains(search) ||
                p.LastName.Contains(search) ||
                (p.FirstName + " " + p.LastName).Contains(search) ||
                (p.PhoneNumber != null &&
                 p.PhoneNumber.Contains(search)) ||
                (p.Email != null &&
                 p.Email.Contains(search)) ||
                p.Id.ToString() == search);
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return await query
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    // Get a patient by ID
    public async Task<Patient?> GetByIdAsync(int id)
    {
        await EnsureStaffAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        return await db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    // Get a patient using their account ID
    public async Task<Patient?> GetByUserIdAsync(
        string userId)
    {
        var user = await GetCurrentUserAsync();

        var currentUserId = user.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var isStaff = user.IsInRole("Admin") ||
                      user.IsInRole("Receptionist");

        if (!isStaff &&
            (!user.IsInRole("Patient") ||
             currentUserId != userId))
        {
            throw new UnauthorizedAccessException(
                "Access denied.");
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        await using var db =
            await _factory.CreateDbContextAsync();

        return await db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);
    }

    // Create a walk-in patient
    public async Task<Patient> CreateAsync(Patient patient)
    {
        await EnsureStaffAsync();

        ValidatePatient(patient);

        await using var db =
            await _factory.CreateDbContextAsync();

        patient.Id = 0;
        patient.UserId = null;
        patient.User = null;
        patient.CreatedAt = DateTime.UtcNow;
        patient.UpdatedAt = null;

        await CheckDuplicateAsync(db, patient);

        db.Patients.Add(patient);

        await db.SaveChangesAsync();

        return patient;
    }

    // Update an existing patient
    public async Task<bool> UpdateAsync(Patient patient)
    {
        await EnsureStaffAsync();

        ValidatePatient(patient);

        await using var db =
            await _factory.CreateDbContextAsync();

        var existing = await db.Patients
            .FirstOrDefaultAsync(p => p.Id == patient.Id);

        if (existing is null)
        {
            return false;
        }

        await CheckDuplicateAsync(db, patient);

        // Personal information
        existing.FirstName = patient.FirstName;
        existing.LastName = patient.LastName;
        existing.DateOfBirth = patient.DateOfBirth;
        existing.Gender = patient.Gender;

        // Contact information
        existing.PhoneNumber = patient.PhoneNumber;
        existing.Email = patient.Email;
        existing.Address = patient.Address;

        // Medical information
        existing.BloodGroup = patient.BloodGroup;
        existing.Allergies = patient.Allergies;

        // Emergency contact
        existing.EmergencyContactName =
            patient.EmergencyContactName;

        existing.EmergencyContactPhone =
            patient.EmergencyContactPhone;

        existing.EmergencyContactRelationship =
            patient.EmergencyContactRelationship;

        // Insurance information
        existing.InsuranceProvider =
            patient.InsuranceProvider;

        existing.InsurancePolicyNumber =
            patient.InsurancePolicyNumber;

        existing.InsuranceExpiryDate =
            patient.InsuranceExpiryDate;

        // Record tracking
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return true;
    }

    // Count all patients
    public async Task<int> CountAsync()
    {
        await EnsureStaffAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        return await db.Patients.CountAsync();
    }

    // Validate patient information
    private static void ValidatePatient(Patient patient)
    {
        ArgumentNullException.ThrowIfNull(patient);

        patient.FirstName =
            (patient.FirstName ?? "").Trim();

        patient.LastName =
            (patient.LastName ?? "").Trim();

        patient.PhoneNumber =
            NormalizeOptional(patient.PhoneNumber);

        patient.Email =
            NormalizeOptional(patient.Email);

        patient.EmergencyContactPhone =
            NormalizeOptional(patient.EmergencyContactPhone);

        Validator.ValidateObject(
            patient,
            new ValidationContext(patient),
            validateAllProperties: true);

        if (patient.DateOfBirth.HasValue &&
            patient.DateOfBirth.Value >
            DateOnly.FromDateTime(DateTime.Today))
        {
            throw new ValidationException(
                "Date of birth cannot be in the future.");
        }

        var validBloodGroups = new[]
        {
            "A+", "A-", "B+", "B-",
            "AB+", "AB-", "O+", "O-"
        };

        patient.BloodGroup =
            NormalizeOptional(patient.BloodGroup);

        if (patient.BloodGroup is not null &&
            !validBloodGroups.Contains(patient.BloodGroup))
        {
            throw new ValidationException(
                "Invalid blood group.");
        }
    }

    // Check for potential duplicate patient records
    private static async Task CheckDuplicateAsync(
        ApplicationDbContext db,
        Patient patient)
    {
        if (!patient.DateOfBirth.HasValue)
        {
            return;
        }

        var duplicate = await db.Patients.AnyAsync(p =>
            p.Id != patient.Id &&
            p.FirstName == patient.FirstName &&
            p.LastName == patient.LastName &&
            p.DateOfBirth == patient.DateOfBirth);

        if (duplicate)
        {
            throw new ValidationException(
                "A patient with the same name and date " +
                "of birth already exists. " +
                "Verify the existing record.");
        }
    }

    // Get the currently authenticated user
    private async Task<ClaimsPrincipal> GetCurrentUserAsync()
    {
        var state = await _authProvider
            .GetAuthenticationStateAsync();

        if (state.User.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException(
                "Authentication required.");
        }

        return state.User;
    }

    // Restrict operations to authorised hospital staff
    private async Task EnsureStaffAsync()
    {
        var user = await GetCurrentUserAsync();

        if (!user.IsInRole("Admin") &&
            !user.IsInRole("Receptionist"))
        {
            throw new UnauthorizedAccessException(
                "Access denied.");
        }
    }

    // Convert empty optional fields to null
    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}