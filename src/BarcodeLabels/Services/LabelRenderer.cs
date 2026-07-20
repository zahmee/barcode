using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using BarcodeLabels.Models;
using ZXing;

namespace BarcodeLabels.Services;

public class RenderContext
{
    public string StoreName = "";
    public string Currency = "";
}

public static class LabelRenderer
{
    const float PtToMm = 0.352778f;
    const string FontName = "Segoe UI";

    /// <summary>يرسم اللاصق على صورة نقطية بدقة محددة — للمعاينة والاختبار.</summary>
    public static Bitmap RenderPreview(Item item, LabelTemplate t, RenderContext ctx, int dpi = 203)
    {
        int w = Math.Max(1, (int)Math.Round(t.WidthMm / 25.4 * dpi));
        int h = Math.Max(1, (int)Math.Round(t.HeightMm / 25.4 * dpi));
        var bmp = new Bitmap(w, h);
        bmp.SetResolution(dpi, dpi);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.PageUnit = GraphicsUnit.Millimeter;
        Draw(g, new RectangleF(0, 0, (float)t.WidthMm, (float)t.HeightMm), item, t, ctx);
        return bmp;
    }

    /// <summary>يرسم لاصقاً واحداً داخل المستطيل المحدد. يجب أن تكون وحدة الرسم مليمتراً.</summary>
    public static void Draw(Graphics g, RectangleF rect, Item item, LabelTemplate t, RenderContext ctx)
    {
        // تدوير اللاصق كاملاً 180° حول مركزه — للطابعات الحرارية التي تخرج اللاصق مقلوباً
        if (t.Rotate180)
        {
            var state = g.Save();
            g.TranslateTransform(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
            g.RotateTransform(180);
            g.TranslateTransform(-(rect.X + rect.Width / 2f), -(rect.Y + rect.Height / 2f));
            DrawCore(g, rect, item, t, ctx);
            g.Restore(state);
            return;
        }
        DrawCore(g, rect, item, t, ctx);
    }

    static void DrawCore(Graphics g, RectangleF rect, Item item, LabelTemplate t, RenderContext ctx)
    {
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        float m = (float)t.MarginMm;
        // هامش أفقي أصغر من الرأسي حتى يقترب الباركود من حافتي اللاصق يميناً ويساراً
        float mx = Math.Min(m, 0.7f);
        var inner = new RectangleF(rect.X + mx, rect.Y + m, rect.Width - 2 * mx, rect.Height - 2 * m);
        if (inner.Width < 4 || inner.Height < 4) return;

        bool showStore = t.ShowStoreName && !string.IsNullOrWhiteSpace(ctx.StoreName);
        bool storeVertical = showStore && t.StoreNameVertical;
        bool priceVertical = t.ShowPrice && t.PriceVertical;
        // حجم خط اسم المحل قابل للضبط؛ الحد الأدنى لارتفاع/عرض الشريط يوافق الرسم التاريخي عند القيمة الافتراضية 6.5
        float storePt = Math.Max(4f, t.StoreNameFontPt);
        float storeH = showStore && !storeVertical ? Math.Max(3.4f, storePt * PtToMm * 1.35f) : 0f;
        float storeW = storeVertical ? Math.Max(3.8f, storePt * PtToMm * 1.5f) : 0f;
        // شريط السعر العمودي يُحجز على الجانب المقابل لاسم المحل (يسار المحتوى)، وعرضه يتبع حجم خطه
        float priceStripW = priceVertical ? Math.Max(4.2f, t.PriceVerticalFontPt * PtToMm * 1.5f) : 0f;
        var content = new RectangleF(inner.X + priceStripW, inner.Y, inner.Width - storeW - priceStripW, inner.Height);
        if (content.Width < 4) return;
        float codeH = t.ShowCode ? 2.8f : 0f;
        float priceH = t.ShowPrice && !priceVertical ? Math.Max(3.2f, t.PriceFontPt * PtToMm * 1.6f) : 0f;
        // ارتفاع اسم الصنف مضبوط على حجم خطه وعدد أسطره (وليس امتصاص كل الفراغ)
        float nameH = t.ShowName ? Math.Max(3f, t.NameFontPt * PtToMm * 1.3f * Math.Max(1, t.NameMaxLines)) : 0f;
        // مسافة صغيرة ترفع اسم الصنف قليلاً عن الباركود
        float nameGap = t.ShowName ? 1.0f : 0f;

        float barMax = Math.Max(3f, content.Height - storeH - codeH - priceH - nameH - nameGap);
        float barH = Math.Min((float)t.BarcodeHeightMm, barMax);

        if (storeVertical)
        {
            float svm = Math.Min((float)t.StoreNameVerticalMarginMm, inner.Height / 2f - 1f);
            // هامش يميني يُبعد الشريط عن حافة اللاصق اليمنى (بلا إزاحة لمساحة "content" المحجوزة)
            float svrm = Math.Min((float)t.StoreNameVerticalRightMarginMm, storeW - 1f);
            DrawVerticalFitted(g, ctx.StoreName,
                new RectangleF(content.Right, inner.Y + svm, storeW - svrm, inner.Height - 2 * svm), storePt, 4f, true, alignStart: true);
        }

        if (priceVertical)
        {
            float pvm = Math.Min((float)t.PriceVerticalMarginMm, inner.Height / 2f - 1f);
            // هامش يساري يُبعد الشريط عن حافة اللاصق اليسرى
            float plm = Math.Min((float)t.PriceVerticalLeftMarginMm, priceStripW - 1f);
            DrawVerticalFitted(g, FormatPrice(item.Price, ctx.Currency),
                new RectangleF(inner.X + plm, inner.Y + pvm, priceStripW - plm, inner.Height - 2 * pvm), t.PriceVerticalFontPt, 4.5f, true);
        }

        float y = content.Y;

        // اسم المحل الأفقي مثبّت أعلى اللاصق
        if (showStore && !storeVertical)
        {
            DrawFitted(g, ctx.StoreName, new RectangleF(content.X, y, content.Width, storeH), storePt, 4f, true);
            y += storeH;
        }

        // كتلة (الاسم + فراغ + الباركود + الرقم + السعر): تلتصق بأعلى اللاصق عند اسم المحل العمودي (لتلاصق بدايته)،
        // وإلا فهي موسّطة رأسياً في المساحة المتبقية أسفل اسم المحل الأفقي
        float blockH = nameH + nameGap + barH + codeH + priceH;
        float by = storeVertical ? y : y + Math.Max(0f, (content.Bottom - y - blockH) / 2f);

        if (t.ShowName)
        {
            bool nameRtl = HasArabic(item.Name);
            var nameAlign = t.NameAlignment switch
            {
                "يمين" => nameRtl ? StringAlignment.Near : StringAlignment.Far,
                "يسار" => nameRtl ? StringAlignment.Far : StringAlignment.Near,
                _ => StringAlignment.Center
            };
            DrawFitted(g, item.Name, new RectangleF(content.X, by, content.Width, nameH), t.NameFontPt, 4f, t.NameBold, nameAlign);
            by += nameH + nameGap;
        }

        DrawBarcode(g, item.Code, t, content, by, barH);
        by += barH;

        if (t.ShowCode)
        {
            DrawFitted(g, item.Code, new RectangleF(content.X, by, content.Width, codeH), 6f, 4f, false);
            by += codeH;
        }

        if (t.ShowPrice && !priceVertical)
        {
            string price = FormatPrice(item.Price, ctx.Currency);
            DrawFitted(g, price, new RectangleF(content.X, by, content.Width, priceH), t.PriceFontPt, 5f, true);
        }
    }

    static void DrawBarcode(Graphics g, string code, LabelTemplate t, RectangleF inner, float y, float barH)
    {
        if (string.IsNullOrWhiteSpace(code) || barH <= 2) return;

        float dpi = g.DpiX;
        var format = BarcodeService.Resolve(t.BarcodeType, code);
        float widthRatio = (float)(Math.Clamp(t.BarcodeWidthPercent, 50d, 100d) / 100d);
        float targetWmm = format == BarcodeFormat.QR_CODE ? barH : inner.Width * widthRatio;
        int pxW = Math.Max(8, (int)Math.Round(targetWmm / 25.4f * dpi));
        int pxH = Math.Max(8, (int)Math.Round(barH / 25.4f * dpi));
        if (format == BarcodeFormat.QR_CODE) pxW = pxH;

        Bitmap? bar = null;
        try { bar = BarcodeService.Render(code, format, pxW, pxH); }
        catch
        {
            try { bar = BarcodeService.Render(code, BarcodeFormat.CODE_128, pxW, pxH); }
            catch { /* المحتوى غير قابل للترميز إطلاقاً */ }
        }

        if (bar == null)
        {
            DrawFitted(g, code, new RectangleF(inner.X, y, inner.Width, barH), 8f, 5f, false);
            return;
        }

        using (bar)
        {
            // الرسم بحيث تُطابق بكسلات صورة الباركود بكسلات الطابعة تماماً لتبقى الخطوط حادة
            float drawW = bar.Width * 25.4f / dpi;
            float drawH = bar.Height * 25.4f / dpi;
            if (drawW > inner.Width)
            {
                float k = inner.Width / drawW;
                drawW *= k;
                drawH *= k;
            }

            var oldInterp = g.InterpolationMode;
            var oldOffset = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(bar, inner.X + (inner.Width - drawW) / 2f, y + (barH - drawH) / 2f, drawW, drawH);
            g.InterpolationMode = oldInterp;
            g.PixelOffsetMode = oldOffset;
        }
    }

    public static string FormatPrice(double price, string currency)
    {
        string s = price.ToString(price == Math.Floor(price) ? "0" : "0.00", CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(currency) ? s : s + " " + currency;
    }

    static bool HasArabic(string s) => s.Any(c => c >= 0x0600 && c <= 0x06FF);

    static void DrawFitted(Graphics g, string text, RectangleF rect, float maxPt, float minPt, bool bold, StringAlignment align = StringAlignment.Center)
    {
        if (string.IsNullOrWhiteSpace(text) || rect.Width < 1 || rect.Height < 1) return;

        using var fmt = new StringFormat
        {
            Alignment = align,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter
        };
        if (HasArabic(text)) fmt.FormatFlags |= StringFormatFlags.DirectionRightToLeft;

        var style = bold ? FontStyle.Bold : FontStyle.Regular;
        float pt = Math.Max(maxPt, minPt);
        var font = new Font(FontName, pt, style, GraphicsUnit.Point);
        while (pt > minPt)
        {
            var size = g.MeasureString(text, font, (int)Math.Max(1, rect.Width), fmt);
            if (size.Height <= rect.Height && size.Width <= rect.Width + 0.2f) break;
            pt -= 0.5f;
            font.Dispose();
            font = new Font(FontName, pt, style, GraphicsUnit.Point);
        }
        g.DrawString(text, font, Brushes.Black, rect, fmt);
        font.Dispose();
    }

    /// <summary>
    /// يرسم نصاً عمودياً (مُدارًا 270°) داخل rect. عند alignStart=true يُحاذى النص لبداية طول اللاصق (الأعلى)
    /// بدل توسيطه رأسياً — يُستخدم لاسم المحل العمودي حتى يبدأ من أول اللاصق وتلتصق به بقية البيانات.
    /// </summary>
    static void DrawVerticalFitted(Graphics g, string text, RectangleF rect, float maxPt, float minPt, bool bold, bool alignStart = false)
    {
        var state = g.Save();
        g.TranslateTransform(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
        g.RotateTransform(270);
        StringAlignment align = StringAlignment.Center;
        if (alignStart) align = HasArabic(text) ? StringAlignment.Near : StringAlignment.Far;
        DrawFitted(g, text, new RectangleF(-rect.Height / 2f, -rect.Width / 2f, rect.Height, rect.Width), maxPt, minPt, bold, align);
        g.Restore(state);
    }
}
