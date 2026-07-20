namespace BarcodeLabels.Models;

public class Item
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public double Price { get; set; }
    public int LabelCount { get; set; } = 1;
    public string? Notes { get; set; }
    public string UpdatedAt { get; set; } = "";
    public string LastPrintedAt { get; set; } = "";
}
