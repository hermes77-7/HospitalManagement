namespace Hospital_Management_System.Data.Medical;

public class PrescriptionItem
{
    public int Id { get; set; }

    public int PrescriptionId { get; set; }

    public Prescription Prescription { get; set; } = null!;

    public int MedicineId { get; set; }

    public Medicine Medicine { get; set; } = null!;

    /// <summary>Name and strength copied at prescribing time.</summary>
    public string MedicineName { get; set; } = "";

    public string Dosage { get; set; } = "";

    public string Frequency { get; set; } = "";

    public int DurationDays { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}
