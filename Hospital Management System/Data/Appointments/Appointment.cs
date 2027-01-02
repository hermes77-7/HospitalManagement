using System.ComponentModel.DataAnnotations;
using Hospital_Management_System.Data.Administration;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data.Appointments;

[Index(nameof(DoctorId), nameof(StartTime))]
[Index(nameof(PatientId), nameof(StartTime))]
[Index(nameof(Status))]
public class Appointment
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = "";

    [EnumDataType(typeof(AppointmentStatus))]
    public AppointmentStatus Status { get; set; }
        = AppointmentStatus.Pending;

    [StringLength(500)]
    public string? CancellationReason { get; set; }

    [StringLength(450)]
    public string? CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public ICollection<Notification> Notifications
    { get; set; } = new List<Notification>();
}