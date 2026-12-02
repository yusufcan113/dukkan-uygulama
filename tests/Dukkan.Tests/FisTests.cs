using Dukkan;
using Xunit;

namespace Dukkan.Tests;

public class FisTests
{
    static Magaza Yeni()
    {
        var c = Db.Ac("Data Source=:memory:");
        Db.SemaOlustur(c);
        return new Magaza(c);
    }

    [Fact]
    public void FisKalemleri_satis_satirlarini_doner()
    {
        var m = Yeni(); var sise = m.YeniUrun(null, "ŞİŞE", 1250); var bardak = m.YeniUrun(null, "BARDAK", 300);
        var fisId = m.FisKaydet([new(sise, 2, 1250), new(bardak, 1, 300)]);
        var (tarih, kalemler) = m.FisKalemleri(fisId);
        Assert.Equal([new FisKalemi("ŞİŞE", 2, 1250), new FisKalemi("BARDAK", 1, 300)], kalemler);
        Assert.Equal(19, tarih.Length);
    }

    [Fact]
    public void FisKalemleri_geri_alinmis_veya_olmayan_fis_hata_verir()
    {
        var m = Yeni(); var id = m.YeniUrun(null, "A", 100);
        var fisId = m.FisKaydet([new(id, 1, 100)]);
        m.GeriAl(fisId);
        Assert.Equal("Fiş bulunamadı", Assert.Throws<MagazaHatasi>(() => m.FisKalemleri(fisId)).Message);
        Assert.Equal("Fiş bulunamadı", Assert.Throws<MagazaHatasi>(() => m.FisKalemleri(999)).Message);
    }

    [Fact]
    public void FisMetni_baslik_kalemler_toplam_ve_son_satir()
    {
        var l = Fis.FisMetni("2026-12-02 15:01:09", [new("ŞİŞE", 2, 1250), new("BARDAK", 1, 300)]);
        Assert.Equal("Utku Züccaciye", l[0].Trim());
        Assert.Contains(l, s => s.Trim() == "02.12.2026 15:01");
        var i = l.FindIndex(s => s.Trim() == "ŞİŞE");
        Assert.Contains("2 x 12,50", l[i + 1]);
        Assert.EndsWith("25,00", l[i + 1]);
        Assert.Contains(l, s => s.StartsWith("TOPLAM") && s.EndsWith("28,00 TL"));
        Assert.Equal("Bilgi fişidir, mali değeri yoktur", l.Last().Trim());
    }

    [Fact]
    public void FisMetni_uzun_ad_ve_buyuk_tutar_42_karakteri_asmaz()
    {
        var l = Fis.FisMetni("2026-12-02 15:01:09", [new(new string('A', 60), 25, 123450)]);
        Assert.All(l, s => Assert.True(s.Length <= 42));
        Assert.Contains(l, s => s.Contains("25 x 1234,50"));
        Assert.Contains(l, s => s.Contains("30862,50"));
    }

    [Fact]
    public void YaziBoyu_72mm_alana_sigar_genis_kagitta_9_punto()
    {
        var alan = 72 / 25.4f * 100;   // 72 mm, 1/100 inç
        var boy = Fis.YaziBoyu(alan);
        Assert.True(boy < 9 && 42 * 0.5498f * boy <= alan * 0.72f);
        Assert.Equal(9f, Fis.YaziBoyu(800));
        Assert.Equal(9f, Fis.YaziBoyu(0));   // sürücü alanı bildirmezse
    }
}
