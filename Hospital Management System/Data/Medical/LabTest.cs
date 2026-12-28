namespace Hospital_Management_System.Data.Medical;

public class LabTest
{
    public int Id { get; set; }

    public int ConsultationId { get; set; }

    public Consultation Consultation { get; set; } = null!;

    public string TestName { get; set; } = "";

    public LabTestStatus Status { get; set; } = LabTestStatus.Requested;

    public decimal Price { get; set; }

    public string? Result { get; set; }

    public string? ResultNotes { get; set; }

    public DateTime RequestedAt { get; set; }

    public DateTime? ResultedAt { get; set; }
}
