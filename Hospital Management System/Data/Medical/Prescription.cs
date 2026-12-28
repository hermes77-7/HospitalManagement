namespace Hospital_Management_System.Data.Medical;

public class Prescription
{
    public int Id { get; set; }

    public int ConsultationId { get; set; }

    public Consultation Consultation { get; set; } = null!;

    public DateTime IssuedAt { get; set; }

    public string Notes { get; set; } = "";

    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
}
