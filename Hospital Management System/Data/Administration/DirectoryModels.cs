using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data.Administration;

[Index(nameof(Name), IsUnique = true)]
public class Department
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
}

[Index(nameof(Name), IsUnique = true)]
public class Specialty
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
}

[Index(nameof(UserId), IsUnique = true)]
[Index(nameof(LicenseNumber), IsUnique = true)]
public class Doctor
{
    public int Id { get; set; }
    [Required, StringLength(450)]
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Range(1, int.MaxValue)]
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    [Required, StringLength(50)]
    public string LicenseNumber { get; set; } = "";
    [Precision(12, 2), Range(typeof(decimal), "0", "9999999999.99")]
    public decimal ConsultationFee { get; set; }
    public ICollection<Specialty> Specialties { get; set; } = [];
}

public class Availability
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek Day { get; set; }
    public TimeOnly StartTime { get; set; } = new(9, 0);
    public TimeOnly EndTime { get; set; } = new(17, 0);
    [Range(1, 720)]
    public int SlotMinutes { get; set; } = 30;
}

public class DoctorLeave
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(1);
}

// Developer 2 can extend this file with clinical and demographic fields.
[Index(nameof(UserId), IsUnique = true)]
[Index(nameof(LastName), nameof(FirstName))]
[Index(nameof(PhoneNumber))]
public class Patient
{
    public int Id { get; set; }

    // Optional link to an online account
    [StringLength(450)]
    public string? UserId { get; set; }

    public ApplicationUser? User { get; set; }

    // Personal information
    [Required, StringLength(60)]
    public string FirstName { get; set; } = "";

    [Required, StringLength(60)]
    public string LastName { get; set; } = "";

    public DateOnly? DateOfBirth { get; set; }

    [StringLength(20)]
    public string? Gender { get; set; }

    // Contact information
    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    // Medical information
    [StringLength(5)]
    public string? BloodGroup { get; set; }

    [StringLength(1000)]
    public string? Allergies { get; set; }

    // Emergency contact
    [StringLength(120)]
    public string? EmergencyContactName { get; set; }

    [Phone, StringLength(30)]
    public string? EmergencyContactPhone { get; set; }

    [StringLength(50)]
    public string? EmergencyContactRelationship { get; set; }

    // Insurance information
    [StringLength(120)]
    public string? InsuranceProvider { get; set; }

    [StringLength(100)]
    public string? InsurancePolicyNumber { get; set; }

    public DateOnly? InsuranceExpiryDate { get; set; }

    // Record tracking
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}