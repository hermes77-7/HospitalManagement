namespace Hospital_Management_System.Data.Medical;

public class Consultation
{
    public int Id { get; set; }

    /// <summary>Key of the appointment owned by Developer 2.</summary>
    public int AppointmentId { get; set; }

    public string PatientUserId { get; set; } = "";

    public string PatientName { get; set; } = "";

    public string TreatingDoctorUserId { get; set; } = "";

    public string TreatingDoctorName { get; set; } = "";

    public DateTime AppointmentAt { get; set; }

    public string Symptoms { get; set; } = "";

    public string Diagnosis { get; set; } = "";

    public string Notes { get; set; } = "";

    public ConsultationStatus Status { get; set; } = ConsultationStatus.InProgress;

    public DateTime CreatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();

    public ICollection<LabTest> LabTests { get; set; } = new List<LabTest>();
}
