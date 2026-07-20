using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;

namespace BarcodeLabels.Services;

public static class BarcodeService
{
    public static readonly string[] Types = { "Code128", "EAN13", "QR", "Auto" };

    public static BarcodeFormat Resolve(string type, string content) => type switch
    {
        "EAN13" => BarcodeFormat.EAN_13,
        "QR" => BarcodeFormat.QR_CODE,
        "Auto" => LooksLikeEan13(content) ? BarcodeFormat.EAN_13 : BarcodeFormat.CODE_128,
        _ => BarcodeFormat.CODE_128
    };

    public static bool LooksLikeEan13(string s)
    {
        if (s.Length == 12 && s.All(char.IsAsciiDigit)) return true;
        if (s.Length == 13 && s.All(char.IsAsciiDigit)) return Ean13CheckDigit(s) == s[12];
        return false;
    }

    static char Ean13CheckDigit(string digits)
    {
        int sum = 0;
        for (int i = 0; i < 12; i++)
        {
            int n = digits[i] - '0';
            sum += i % 2 == 0 ? n : n * 3;
        }
        return (char)('0' + (10 - sum % 10) % 10);
    }

    public static Bitmap Render(string content, BarcodeFormat format, int widthPx, int heightPx)
    {
        var writer = new BarcodeWriter
        {
            Format = format,
            Options = new EncodingOptions
            {
                Width = widthPx,
                Height = heightPx,
                Margin = format == BarcodeFormat.QR_CODE ? 1 : 0,
                PureBarcode = true
            }
        };
        return writer.Write(content);
    }

    public static string? TryDecode(Bitmap bmp)
    {
        var reader = new BarcodeReader { Options = new DecodingOptions { TryHarder = true } };
        return reader.Decode(bmp)?.Text;
    }
}
