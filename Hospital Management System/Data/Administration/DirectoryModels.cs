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
public class Patient
{
    public int Id { get; set; }
    [StringLength(450)]
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
}
