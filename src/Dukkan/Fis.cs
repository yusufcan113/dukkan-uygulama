using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;

namespace Dukkan;

public static class Fis
{
    const int Genislik = 42; // 80 mm rulo, Consolas 9

    static string Tutar(long kurus) => (kurus / 100m).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');

    static string Orta(string s)
    {
        s = s.Length > Genislik ? s[..Genislik] : s;
        return s.PadLeft((Genislik + s.Length) / 2);
    }

    static string IkiYan(string sol, string sag)
    {
        var yer = Genislik - sag.Length - 1;
        if (sol.Length > yer) sol = sol[..Math.Max(0, yer)];
        return sol + " " + sag.PadLeft(Genislik - sol.Length - 1);
    }

    public static List<string> FisMetni(string tarih, IReadOnlyList<FisKalemi> kalemler)
    {
        var t = DateTime.ParseExact(tarih, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var cizgi = new string('-', Genislik);
        var l = new List<string> { Orta("Utku Züccaciye"), Orta(t.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)), cizgi };
        long toplam = 0;
        foreach (var k in kalemler)
        {
            var tutar = k.Adet * k.BirimKurus;
            toplam += tutar;
            l.Add(k.Ad.Length > Genislik ? k.Ad[..Genislik] : k.Ad);
            l.Add($"{k.Adet} x {Tutar(k.BirimKurus)}   {Tutar(tutar)}".PadLeft(Genislik));
        }
        l.Add(cizgi);
        l.Add(IkiYan("TOPLAM", Tutar(toplam) + " TL"));
        l.Add("");
        l.Add(Orta("Bilgi fişidir, mali değeri yoktur"));
        return l;
    }

    public static void Yazdir(IReadOnlyList<string> satirlar)
    {
        using var doc = new PrintDocument { PrintController = new StandardPrintController() };
        if (!doc.PrinterSettings.IsValid) throw new MagazaHatasi("Yazıcı bulunamadı");
        using var yazi = new Font("Consolas", 9);
        doc.PrintPage += (_, e) =>
        {
            float y = 0;
            foreach (var s in satirlar)
            {
                e.Graphics!.DrawString(s, yazi, Brushes.Black, 0, y);
                y += yazi.GetHeight(e.Graphics);
            }
            e.HasMorePages = false;
        };
        try { doc.Print(); }
        catch (Exception e) { throw new MagazaHatasi("Fiş basılamadı: " + e.Message); }
    }
}
