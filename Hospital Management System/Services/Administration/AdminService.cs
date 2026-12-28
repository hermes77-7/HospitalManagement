using System.ComponentModel.DataAnnotations;
using System.Data;
using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Administration;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Administration;

public sealed class StaffInput
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 10)]
    public string Password { get; set; } = "";
    [Required]
    public string Role { get; set; } = IdentitySeeder.Receptionist;
}
public sealed class AdminService(IServiceScopeFactory scopes, AuthenticationStateProvider authentication)
{
    public static IReadOnlyList<string> StaffRoles { get; } =
        Array.AsReadOnly(new[] { IdentitySeeder.Receptionist, IdentitySeeder.Doctor, IdentitySeeder.Admin });

    public async Task<TResult> ReadAsync<TResult>(Func<ApplicationDbContext, Task<TResult>> query)
    {
        await AuthorizeAsync();
        await using var scope = scopes.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public async Task<string[]> CreateStaffAsync(StaffInput input)
    {
        await AuthorizeAsync();
        Validator.ValidateObject(input, new ValidationContext(input), true);
        if (!StaffRoles.Contains(input.Role))
            return ["Select a staff role."];
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var email = input.Email.Trim();
        var user = new ApplicationUser { Email = email, UserName = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, input.Password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, input.Role);
        if (result.Succeeded)
            await transaction.CommitAsync();
        return result.Errors.Select(error => error.Description).ToArray();
    }

    public Task SaveDepartmentAsync(Department form) => WriteAsync(async db =>
    {
        Validate(form);
        var department = form.Id == 0 ? new Department() : await FindAsync<Department>(db, form.Id);
        department.Name = form.Name.Trim();
        if (form.Id == 0) db.Departments.Add(department);
    });

    public Task SaveSpecialtyAsync(Specialty form) => WriteAsync(async db =>
    {
        Validate(form);
        var specialty = form.Id == 0 ? new Specialty() : await FindAsync<Specialty>(db, form.Id);
        specialty.Name = form.Name.Trim();
        if (form.Id == 0) db.Specialties.Add(specialty);
    });

    public Task SaveDoctorAsync(Doctor form, int[] specialtyIds) => WriteAsync(async db =>
    {
        Validate(form);
        if (!await db.Users.AnyAsync(u => u.Id == form.UserId &&
            db.UserRoles.Any(ur => ur.UserId == u.Id &&
                db.Roles.Any(r => r.Id == ur.RoleId && r.Name == IdentitySeeder.Doctor))))
            throw new ValidationException("Select an account with the Doctor role.");

        var doctor = form.Id == 0 ? new Doctor() :
            await db.Doctors.Include(d => d.Specialties).SingleOrDefaultAsync(d => d.Id == form.Id)
            ?? throw new ValidationException("The doctor profile no longer exists.");
        if (form.Id != 0 && doctor.UserId != form.UserId)
            throw new ValidationException("An existing profile must keep its original doctor account.");

        var selectedIds = specialtyIds.Distinct().ToArray();
        var selected = await db.Specialties.Where(s => selectedIds.Contains(s.Id)).ToListAsync();
        if (selected.Count != selectedIds.Length)
            throw new ValidationException("One or more selected specialties no longer exist.");
        doctor.UserId = form.UserId;
        doctor.DepartmentId = form.DepartmentId;
        doctor.LicenseNumber = form.LicenseNumber.Trim();
        doctor.ConsultationFee = form.ConsultationFee;
        doctor.Specialties = selected;
        if (form.Id == 0) db.Doctors.Add(doctor);
    });

    public Task SaveAvailabilityAsync(Availability form) => WriteAsync(async db =>
    {
        Validate(form);
        if (!ScheduleRules.IsValid(form))
            throw new ValidationException("Enter an end time after the start and allow time for at least one slot.");
        var periods = await db.Availability.AsNoTracking()
            .Where(a => a.Id != form.Id && a.DoctorId == form.DoctorId && a.Day == form.Day).ToListAsync();
        if (periods.Any(period => ScheduleRules.Overlaps(period, form)))
            throw new ValidationException("This period overlaps another working period for the doctor.");
        var period = form.Id == 0 ? new Availability() : await FindAsync<Availability>(db, form.Id);
        period.DoctorId = form.DoctorId;
        period.Day = form.Day;
        period.StartTime = form.StartTime;
        period.EndTime = form.EndTime;
        period.SlotMinutes = form.SlotMinutes;
        if (form.Id == 0) db.Availability.Add(period);
    }, IsolationLevel.Serializable);

    public Task SaveLeaveAsync(DoctorLeave form) => WriteAsync(async db =>
    {
        Validate(form);
        if (!ScheduleRules.IsValid(form))
            throw new ValidationException("The return date must be after the first day of leave.");
        var leave = form.Id == 0 ? new DoctorLeave() : await FindAsync<DoctorLeave>(db, form.Id);
        leave.DoctorId = form.DoctorId;
        leave.StartDate = form.StartDate.Date;
        leave.EndDate = form.EndDate.Date;
        if (!ScheduleRules.IsValid(leave))
            throw new ValidationException("The return date must be after the first day of leave.");
        if (form.Id == 0) db.DoctorLeaves.Add(leave);
    });

    public Task DeleteDepartmentAsync(int id) => DeleteAsync<Department>(id);
    public Task DeleteSpecialtyAsync(int id) => DeleteAsync<Specialty>(id);
    public Task DeleteDoctorAsync(int id) => DeleteAsync<Doctor>(id);
    public Task DeleteAvailabilityAsync(int id) => DeleteAsync<Availability>(id);
    public Task DeleteLeaveAsync(int id) => DeleteAsync<DoctorLeave>(id);

    private Task DeleteAsync<TEntity>(int id) where TEntity : class =>
        WriteAsync(async db => { db.Remove(await FindAsync<TEntity>(db, id)); });

    private async Task WriteAsync(Func<ApplicationDbContext, Task> change,
        IsolationLevel isolation = IsolationLevel.ReadCommitted)
    {
        await AuthorizeAsync();
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(isolation);
        await change(db);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task AuthorizeAsync()
    {
        var user = (await authentication.GetAuthenticationStateAsync()).User;
        if (!user.IsInRole(IdentitySeeder.Admin))
            throw new UnauthorizedAccessException();
    }

    private static async Task<TEntity> FindAsync<TEntity>(ApplicationDbContext db, int id) where TEntity : class =>
        await db.Set<TEntity>().FindAsync(id) ?? throw new ValidationException("The record no longer exists.");

    private static void Validate(object model) =>
        Validator.ValidateObject(model, new ValidationContext(model), true);
}
