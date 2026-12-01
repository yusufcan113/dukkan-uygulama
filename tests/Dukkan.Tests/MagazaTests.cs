using Dukkan;
using Xunit;

namespace Dukkan.Tests;

public class MagazaTests
{
    static Magaza Yeni()
    {
        var c = Db.Ac("Data Source=:memory:");
        Db.SemaOlustur(c);
        return new Magaza(c);
    }

    [Fact]
    public void AdaGoreAra_turkce_harf_ve_kucuk_harf_duyarsiz()
    {
        var m = Yeni(); m.YeniUrun(null, "IŞIK LAMBASI", 1000);
        Assert.Single(m.AdaGoreAra("ışık"));
        Assert.Single(m.AdaGoreAra("lamba"));
    }

    [Fact]
    public void AdaGoreAra_joker_karakterleri_harfiyen_arar()
    {
        var m = Yeni(); m.YeniUrun(null, "A_B KUTU", 100); m.YeniUrun(null, "AXB KUTU", 100);
        Assert.Equal("A_B KUTU", Assert.Single(m.AdaGoreAra("a_b")).Ad);
    }

    [Fact(Skip = "Görev 3")]
    public void AdaGoreAra_pasifleri_getirmez_BarkodlaBul_getirir()
    {
        // Görev 3'te yorumu kaldır (Duzenle o zaman yazılır):
        // var m = Yeni(); var id = m.YeniUrun("869", "LEĞEN", 100);
        // m.Duzenle(id, "869", "LEĞEN", 100, 0, pasif: true);
        // Assert.Empty(m.AdaGoreAra("leğen"));
        // Assert.True(Assert.Single(m.BarkodlaBul("869")).Pasif);
    }

    [Fact]
    public void BarkodlaBul_tekrar_eden_barkodda_hepsini_doner()
    {
        var m = Yeni(); m.YeniUrun("8699120035539", "A", 1); m.YeniUrun("8699120035539", "B", 1);
        Assert.Equal(2, m.BarkodlaBul("8699120035539").Count);
    }

    [Fact]
    public void YeniUrun_bos_barkodu_null_kaydeder_bos_adi_reddeder()
    {
        var m = Yeni();
        Assert.Null(m.Getir(m.YeniUrun("  ", "X", 1)).Barkod);
        Assert.Throws<MagazaHatasi>(() => m.YeniUrun(null, "  ", 1));
        Assert.Throws<MagazaHatasi>(() => m.YeniUrun(null, "X", -1));
    }
}
