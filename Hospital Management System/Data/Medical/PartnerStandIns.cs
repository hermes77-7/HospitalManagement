namespace Hospital_Management_System.Data.Medical;

/// <summary>
/// Local stand-in for Developer 2's Appointment until that branch is merged.
/// The clinical services talk to <c>IAppointmentGateway</c>, not to this table directly.
/// </summary>
public class IntegrationAppointment
{
    public int Id { get; set; }

    public string? DemoKey { get; set; }

    public string PatientUserId { get; set; } = "";

    public string PatientName { get; set; } = "";

    public string DoctorUserId { get; set; } = "";

    public string DoctorName { get; set; } = "";

    public DateTime ScheduledAt { get; set; }

    public string Status { get; set; } = "Confirmed";
}

/// <summary>
/// Local stand-in for Developer 4's Invoice. One row per consultation keeps completion idempotent.
/// </summary>
public class IntegrationInvoice
{
    public int Id { get; set; }

    public int ConsultationId { get; set; }

    public string PatientUserId { get; set; } = "";

    public string PatientName { get; set; } = "";

    public decimal Total { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<IntegrationInvoiceLine> Lines { get; set; } = new List<IntegrationInvoiceLine>();
}

public class IntegrationInvoiceLine
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public IntegrationInvoice Invoice { get; set; } = null!;

    public string Description { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}
