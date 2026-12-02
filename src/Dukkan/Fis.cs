using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;

namespace Dukkan;

public static class Fis
{
    const int Genislik = 42; // 80 mm rulo

    // 42 sütun basılabilir alana sığsın: Rongta 80 mm'de alan ~72 mm, Consolas 9 ise ~73 mm tutar (sağ kenar kesilir).
    // Consolas karakter genişliği 0,55 em; alan 1/100 inç (PrintableArea), 1 inç = 72 punto.
    public static float YaziBoyu(float alanYuzdeInc) => alanYuzdeInc <= 0 ? 9f : Math.Min(9f, alanYuzdeInc * 0.72f / (Genislik * 0.5498f) * 0.98f);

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
        var boy = YaziBoyu(doc.DefaultPageSettings.PrintableArea.Width);
        using var yazi = new Font("Consolas", boy);
        using var kalin = new Font("Consolas", boy, FontStyle.Bold);   // Consolas kalın da aynı genişlikte: 42 sütun bozulmaz
        using var baslik = new Font("Consolas", 13, FontStyle.Bold);
        using var orta = new StringFormat { Alignment = StringAlignment.Center };
        doc.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            var genislik = g.MeasureString(new string('-', Genislik), yazi).Width;
            float y = 0;
            for (int i = 0; i < satirlar.Count; i++)
            {
                var s = satirlar[i];
                if (i == 0)   // dükkan adı: büyük, kalın, ortalı
                {
                    g.DrawString(s.Trim(), baslik, Brushes.Black, new RectangleF(0, y, genislik, baslik.GetHeight(g)), orta);
                    y += baslik.GetHeight(g);
                    continue;
                }
                var f = s.StartsWith("TOPLAM") ? kalin : yazi;
                g.DrawString(s, f, Brushes.Black, 0, y);
                y += f.GetHeight(g);
            }
            e.HasMorePages = false;
        };
        try { doc.Print(); }
        catch (Exception e) { throw new MagazaHatasi("Fiş basılamadı: " + e.Message); }
    }
}
