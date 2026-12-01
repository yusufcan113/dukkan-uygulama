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

    [Fact]
    public void AdaGoreAra_pasifleri_getirmez_BarkodlaBul_getirir()
    {
        var m = Yeni(); var id = m.YeniUrun("869", "LEĞEN", 100);
        m.Duzenle(id, "869", "LEĞEN", 100, 0, pasif: true);
        Assert.Empty(m.AdaGoreAra("leğen"));
        Assert.True(Assert.Single(m.BarkodlaBul("869")).Pasif);
    }

    [Fact]
    public void SatisYap_stoktan_duser_kayitli_fiyati_degistirmez()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 18000); m.MalGirisi(id, 5, null);
        Assert.Equal(3, m.SatisYap(id, 2, 15000));
        Assert.Equal(18000, m.Getir(id).SatisKurus);
    }

    [Fact]
    public void SatisYap_stok_eksiye_dusebilir()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        Assert.Equal(-1, m.SatisYap(id, 1, 100));
    }

    [Fact]
    public void SatisYap_pasif_urunu_ve_gecersiz_adedi_reddeder()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        Assert.Throws<MagazaHatasi>(() => m.SatisYap(id, 0, 100));
        Assert.Throws<MagazaHatasi>(() => m.SatisYap(id, 1, -5));
        m.Duzenle(id, "1", "A", 100, 0, pasif: true);
        Assert.Throws<MagazaHatasi>(() => m.SatisYap(id, 1, 100));
    }

    [Fact]
    public void MalGirisi_stok_ekler_ve_istenirse_fiyati_gunceller()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        Assert.Equal(12, m.MalGirisi(id, 12, 150));
        Assert.Equal(150, m.Getir(id).SatisKurus);
    }

    [Fact(Skip = "Görev 4")]
    public void Duzenle_stok_degisirse_duzeltme_kaydi_olusur_degismezse_olusmaz()
    {
        // Görev 4'te yorumu kaldır (Son o zaman yazılır):
        // var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        // m.Duzenle(id, "1", "B", 100, 0, false);
        // Assert.Null(m.Son("urunler"));
        // m.Duzenle(id, "1", "B", 100, 7, false);
        // Assert.Equal("duzeltme", m.Son("urunler")!.Tur);
        // Assert.Equal(7, m.Getir(id).Stok);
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
