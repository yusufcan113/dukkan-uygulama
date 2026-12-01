using System.Globalization;
using System.Text.RegularExpressions;

namespace Dukkan;

public static class Metin
{
    static readonly CultureInfo Tr = new("tr-TR");

    // Kayıtlı adlarda İ/Ğ/Ş yerine çoğu zaman I/G/S yazılmış: iki yazım da eşleşsin diye harfler katlanır.
    public static string Normalize(string s)
    {
        var b = Regex.Replace(s.Trim(), @"\s+", " ").ToUpper(Tr).ToCharArray();
        for (int i = 0; i < b.Length; i++)
        {
            var j = "İĞŞÇÖÜ".IndexOf(b[i]);
            if (j >= 0) b[i] = "IGSCOU"[j];
        }
        return new string(b);
    }

    public static string LikeKacis(string s)
        => s.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
