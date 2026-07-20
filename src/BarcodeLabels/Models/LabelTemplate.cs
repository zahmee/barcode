namespace BarcodeLabels.Models;

public class LabelTemplate
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public double WidthMm { get; set; } = 38;
    public double HeightMm { get; set; } = 25;
    public double MarginMm { get; set; } = 1.5;
    public int LabelsPerRow { get; set; } = 1;
    public double GapMm { get; set; } = 2;
    public bool ShowStoreName { get; set; } = true;
    public float StoreNameFontPt { get; set; } = 6.5f;
    public bool StoreNameVertical { get; set; }
    public double StoreNameVerticalMarginMm { get; set; }
    public double StoreNameVerticalRightMarginMm { get; set; }
    public bool ShowName { get; set; } = true;
    public string NameAlignment { get; set; } = "وسط";
    public int NameMaxLines { get; set; } = 1;
    public bool NameBold { get; set; }
    public bool ShowPrice { get; set; } = true;
    public bool PriceVertical { get; set; }
    public double PriceVerticalMarginMm { get; set; }
    public double PriceVerticalLeftMarginMm { get; set; }
    public bool ShowCode { get; set; } = true;
    public float NameFontPt { get; set; } = 7;
    public float PriceFontPt { get; set; } = 8;
    public float PriceVerticalFontPt { get; set; } = 10;
    public double BarcodeHeightMm { get; set; } = 8;
    public double BarcodeWidthPercent { get; set; } = 88;
    public string BarcodeType { get; set; } = "Code128";
    public int SeparatorLabels { get; set; }
    public bool Rotate180 { get; set; }
    public bool IsDefault { get; set; }

    public LabelTemplate Clone() => (LabelTemplate)MemberwiseClone();
}
