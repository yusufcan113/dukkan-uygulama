using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Dukkan;

public static class Aktarim
{
    static long Kurus(string x) => (long)Math.Round(decimal.Parse(x, CultureInfo.InvariantCulture) * 100);

    public static (string EskiKod, Urun Urun) SatirOku(string satir)
    {
        var a = satir.Split('\t');
        if (a.Length != 7) throw new FormatException(satir);
        var urun = new Urun(0, a[1] == "" ? null : a[1], a[2], Kurus(a[3]), Kurus(a[4]),
            long.Parse(a[5], CultureInfo.InvariantCulture), int.Parse(a[6], CultureInfo.InvariantCulture) != 0);
        return (a[0], urun);
    }

    public static int Calistir(string[] args)
    {
        if (args.Length != 3) { Console.WriteLine("Kullanım: Dukkan.exe --aktar <girdi.tsv> <hedef.db>"); return 1; }
        var (tsv, hedef) = (args[1], args[2]);
        if (File.Exists(hedef)) { Console.WriteLine($"Hedef zaten var, silmeden önce yedekle: {hedef}"); return 1; }
        SqliteConnection? c = null;
        try
        {
            c = Db.Ac($"Data Source={hedef}");
            Db.SemaOlustur(c);
            int n = 0;
            using (var tx = c.BeginTransaction())
            {
                using var cmd = c.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO urun (barkod, ad, ad_arama, satis_kurus, alis_kurus, stok, pasif, eski_kod) VALUES ($b,$a,$aa,$s,$al,$st,$p,$k)";
                foreach (var satir in File.ReadLines(tsv, Encoding.UTF8))
                {
                    if (satir.Trim().Length == 0) continue;
                    var (kod, u) = SatirOku(satir);
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("$b", (object?)u.Barkod ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("$a", u.Ad);
                    cmd.Parameters.AddWithValue("$aa", Metin.Normalize(u.Ad));
                    cmd.Parameters.AddWithValue("$s", u.SatisKurus);
                    cmd.Parameters.AddWithValue("$al", (object?)u.AlisKurus ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("$st", u.Stok);
                    cmd.Parameters.AddWithValue("$p", u.Pasif ? 1 : 0);
                    cmd.Parameters.AddWithValue("$k", kod);
                    cmd.ExecuteNonQuery();
                    n++;
                }
                tx.Commit();
            }
            Console.WriteLine($"{n} ürün aktarıldı");
            Console.WriteLine(Rapor(c));
            c.Dispose();
            return 0;
        }
        catch (Exception e)
        {
            c?.Dispose();
            SqliteConnection.ClearAllPools();
            try { File.Delete(hedef); } catch { }
            Console.WriteLine($"Aktarım hatası: {e.Message}");
            return 1;
        }
    }

    public static string Rapor(SqliteConnection c)
    {
        var sb = new StringBuilder();
        void Liste(string baslik, string sql)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = sql;
            using var r = cmd.ExecuteReader();
            var satirlar = new List<string>();
            while (r.Read()) satirlar.Add($"{r[0]} | {r[1]} | {r[2]} | {r[3]}");
            sb.AppendLine($"== {baslik} ({satirlar.Count}) ==");
            satirlar.ForEach(s => sb.AppendLine(s));
        }
        Liste("Absürt stok (|stok| > 100000)",
            "SELECT eski_kod, barkod, ad, stok FROM urun WHERE ABS(stok) > 100000 ORDER BY id");
        Liste("Fiyatı 0 olan aktif ürünler",
            "SELECT eski_kod, barkod, ad, satis_kurus FROM urun WHERE satis_kurus = 0 AND pasif = 0 ORDER BY id");
        Liste("Tekrarlanan barkodlar",
            "SELECT u.eski_kod, u.barkod, u.ad, d.n FROM urun u JOIN (SELECT barkod, COUNT(*) n FROM urun WHERE barkod IS NOT NULL GROUP BY barkod HAVING n > 1) d ON d.barkod = u.barkod ORDER BY u.barkod, u.id");
        return sb.ToString();
    }
}
