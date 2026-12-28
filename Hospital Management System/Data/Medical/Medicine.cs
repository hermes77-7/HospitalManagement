namespace Hospital_Management_System.Data.Medical;

public class Medicine
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Strength { get; set; } = "";

    public string Form { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; } = true;
}
