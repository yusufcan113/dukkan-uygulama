using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Dukkan;

public static class Yedek
{
    public static string? Al(SqliteConnection c, string klasor, DateTime bugun, int tut = 10)
    {
        Directory.CreateDirectory(klasor);
        var yol = Path.Combine(klasor, "dukkan-" + bugun.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".db");
        if (File.Exists(yol)) return null;

        // Pooling=False: kapanınca dosya kilidi kalmasın (silme/eski kopyaları temizleme).
        try
        {
            using var hedef = new SqliteConnection($"Data Source={yol};Pooling=False");
            hedef.Open();
            c.BackupDatabase(hedef);
        }
        catch
        {
            File.Delete(yol);   // yarım kopya kalırsa gün içinde yeni yedek alınmaz
            throw;
        }

        // Adlar yyyy-MM-dd olduğu için ada göre sıra = tarihe göre sıra.
        foreach (var eski in Directory.GetFiles(klasor, "dukkan-*.db").OrderByDescending(Path.GetFileName, StringComparer.Ordinal).Skip(tut))
            File.Delete(eski);
        return yol;
    }
}
