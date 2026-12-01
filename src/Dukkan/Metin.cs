using System.Globalization;
using System.Text.RegularExpressions;

namespace Dukkan;

public static class Metin
{
    static readonly CultureInfo Tr = new("tr-TR");

    public static string Normalize(string s)
        => Regex.Replace(s.Trim(), @"\s+", " ").ToUpper(Tr);

    public static string LikeKacis(string s)
        => s.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
