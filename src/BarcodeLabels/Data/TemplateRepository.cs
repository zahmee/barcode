using BarcodeLabels.Models;
using Dapper;

namespace BarcodeLabels.Data;

public static class TemplateRepository
{
    public static List<LabelTemplate> GetAll()
    {
        using var con = Db.Open();
        return con.Query<LabelTemplate>("SELECT * FROM LabelTemplates ORDER BY Id").ToList();
    }

    public static LabelTemplate GetDefault()
    {
        var all = GetAll();
        return all.FirstOrDefault(t => t.IsDefault) ?? all.FirstOrDefault() ?? new LabelTemplate { Name = "38 × 25 مم" };
    }

    public static void Save(LabelTemplate t)
    {
        using var con = Db.Open();
        if (t.Id == 0)
        {
            t.Id = con.ExecuteScalar<long>("""
                INSERT INTO LabelTemplates(Name, WidthMm, HeightMm, MarginMm, LabelsPerRow, GapMm,
                    ShowStoreName, StoreNameFontPt, StoreNameVertical, StoreNameVerticalMarginMm, StoreNameVerticalRightMarginMm, ShowName, NameAlignment, NameMaxLines, NameBold, ShowPrice, PriceVertical, PriceVerticalMarginMm, PriceVerticalLeftMarginMm, ShowCode, NameFontPt, PriceFontPt,
                    PriceVerticalFontPt, BarcodeHeightMm, BarcodeWidthPercent, BarcodeType, SeparatorLabels, Rotate180, IsDefault)
                VALUES(@Name, @WidthMm, @HeightMm, @MarginMm, @LabelsPerRow, @GapMm,
                    @ShowStoreName, @StoreNameFontPt, @StoreNameVertical, @StoreNameVerticalMarginMm, @StoreNameVerticalRightMarginMm, @ShowName, @NameAlignment, @NameMaxLines, @NameBold, @ShowPrice, @PriceVertical, @PriceVerticalMarginMm, @PriceVerticalLeftMarginMm, @ShowCode, @NameFontPt, @PriceFontPt,
                    @PriceVerticalFontPt, @BarcodeHeightMm, @BarcodeWidthPercent, @BarcodeType, @SeparatorLabels, @Rotate180, @IsDefault);
                SELECT last_insert_rowid();
                """, t);
        }
        else
        {
            con.Execute("""
                UPDATE LabelTemplates SET Name = @Name, WidthMm = @WidthMm, HeightMm = @HeightMm,
                    MarginMm = @MarginMm, LabelsPerRow = @LabelsPerRow, GapMm = @GapMm,
                    ShowStoreName = @ShowStoreName, StoreNameFontPt = @StoreNameFontPt, StoreNameVertical = @StoreNameVertical, StoreNameVerticalMarginMm = @StoreNameVerticalMarginMm,
                    StoreNameVerticalRightMarginMm = @StoreNameVerticalRightMarginMm,
                    ShowName = @ShowName, NameAlignment = @NameAlignment, NameMaxLines = @NameMaxLines, NameBold = @NameBold,
                    ShowPrice = @ShowPrice,
                    PriceVertical = @PriceVertical, PriceVerticalMarginMm = @PriceVerticalMarginMm, PriceVerticalLeftMarginMm = @PriceVerticalLeftMarginMm,
                    ShowCode = @ShowCode, NameFontPt = @NameFontPt, PriceFontPt = @PriceFontPt,
                    PriceVerticalFontPt = @PriceVerticalFontPt, BarcodeHeightMm = @BarcodeHeightMm, BarcodeWidthPercent = @BarcodeWidthPercent,
                    BarcodeType = @BarcodeType, SeparatorLabels = @SeparatorLabels, Rotate180 = @Rotate180, IsDefault = @IsDefault
                WHERE Id = @Id
                """, t);
        }
    }

    public static void Delete(long id)
    {
        using var con = Db.Open();
        con.Execute("DELETE FROM LabelTemplates WHERE Id = @id", new { id });
    }

    public static void SetDefault(long id)
    {
        using var con = Db.Open();
        con.Execute("UPDATE LabelTemplates SET IsDefault = (Id = @id)", new { id });
    }
}
