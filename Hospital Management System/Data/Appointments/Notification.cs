using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Data.Appointments;

[Index(nameof(UserId), nameof(IsRead))]
public class Notification
{
    public int Id { get; set; }

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = "";

    public ApplicationUser User { get; set; } = null!;

    public int? AppointmentId { get; set; }

    public Appointment? Appointment { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = "";

    [Required]
    [StringLength(1000)]
    public string Message { get; set; } = "";

    public bool IsRead { get; set; } = false;

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    public DateTime? ReadAt { get; set; }
}