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
    public void AdaGoreAra_bos_metinde_ilk_urunleri_alfabetik_getirir()
    {
        var m = Yeni(); m.YeniUrun(null, "KOVA", 1); m.YeniUrun(null, "ASKI", 1); m.YeniUrun(null, "BEZ", 1);
        var p = m.YeniUrun(null, "AAA", 1); m.Duzenle(p, null, "AAA", 1, 0, pasif: true, null);
        Assert.Equal(["ASKI", "BEZ"], m.AdaGoreAra("", 2).Select(u => u.Ad));
    }

    [Fact]
    public void AdaGoreAra_kelimeleri_ayri_ayri_ve_sirasiz_arar()
    {
        var m = Yeni(); m.YeniUrun(null, "TİTİZ WC FIRÇA", 1000); m.YeniUrun(null, "TİTİZ KOVA", 1000);
        Assert.Equal("TİTİZ WC FIRÇA", Assert.Single(m.AdaGoreAra("titiz fırça")).Ad);
        Assert.Single(m.AdaGoreAra("fırça  titiz"));
        Assert.Equal(2, m.AdaGoreAra("titiz").Count);
    }

    [Fact]
    public void MusteriAra_kelimeleri_ayri_ayri_ve_sirasiz_arar()
    {
        var m = Yeni(); m.YeniMusteri("Ayşe Nur Yılmaz", null); m.YeniMusteri("Ayşe Kaya", null);
        Assert.Equal("Ayşe Nur Yılmaz", Assert.Single(m.MusteriAra("ayşe yılmaz")).Ad);
        Assert.Single(m.MusteriAra("yilmaz ayse"));
        Assert.Equal(2, m.MusteriAra("ayşe").Count);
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
        m.Duzenle(id, "869", "LEĞEN", 100, 0, pasif: true, null);
        Assert.Empty(m.AdaGoreAra("leğen"));
        Assert.True(Assert.Single(m.BarkodlaBul("869")).Pasif);
    }

    [Fact]
    public void FisKaydet_stoktan_duser_kayitli_fiyati_degistirmez()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 18000); m.MalGirisi(id, 5, null);
        m.FisKaydet([new(id, 2, 15000)]);
        Assert.Equal(3, m.Getir(id).Stok);
        Assert.Equal(18000, m.Getir(id).SatisKurus);
    }

    [Fact]
    public void FisKaydet_stok_eksiye_dusebilir()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        m.FisKaydet([new(id, 1, 100)]);
        Assert.Equal(-1, m.Getir(id).Stok);
    }

    [Fact]
    public void FisKaydet_pasif_urunu_ve_gecersiz_adedi_reddeder()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        Assert.Throws<MagazaHatasi>(() => m.FisKaydet([new(id, 0, 100)]));
        Assert.Throws<MagazaHatasi>(() => m.FisKaydet([new(id, 1, -5)]));
        m.Duzenle(id, "1", "A", 100, 0, pasif: true, null);
        Assert.Throws<MagazaHatasi>(() => m.FisKaydet([new(id, 1, 100)]));
    }

    [Fact]
    public void MalGirisi_stok_ekler_ve_istenirse_fiyati_gunceller()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        Assert.Equal(12, m.MalGirisi(id, 12, 150));
        Assert.Equal(150, m.Getir(id).SatisKurus);
    }

    [Fact]
    public void Duzenle_stok_degisirse_duzeltme_kaydi_olusur_degismezse_olusmaz()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        m.Duzenle(id, "1", "B", 100, 0, false, null);
        Assert.Null(m.Son("urunler"));
        m.Duzenle(id, "1", "B", 100, 7, false, null);
        Assert.Equal("duzeltme", m.Son("urunler")!.Tur);
        Assert.Equal(7, m.Getir(id).Stok);
    }

    [Fact]
    public void GeriAl_satisi_iptal_eder_stoku_geri_verir()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100); m.MalGirisi(id, 5, null);
        m.FisKaydet([new(id, 2, 100)]);
        m.GeriAl(m.Son("satis")!.HareketId);
        Assert.Equal(5, m.Getir(id).Stok);
        Assert.True(m.Son("satis")!.Iptal);
    }

    [Fact]
    public void GeriAl_ayni_kaydi_ikinci_kez_ve_eski_kaydi_reddeder()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        m.FisKaydet([new(id, 1, 100)]); var ilk = m.Son("satis")!.HareketId;
        m.FisKaydet([new(id, 1, 100)]); var son = m.Son("satis")!.HareketId;
        Assert.Throws<MagazaHatasi>(() => m.GeriAl(ilk));
        m.GeriAl(son);
        Assert.Throws<MagazaHatasi>(() => m.GeriAl(son));
        Assert.Throws<MagazaHatasi>(() => m.GeriAl(ilk));
    }

    [Fact]
    public void GeriAl_duzeltme_araya_giren_satisi_korur()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100); m.MalGirisi(id, 10, null);
        m.Duzenle(id, "1", "A", 100, 5, false, null);   // 10 -> 5
        m.FisKaydet([new(id, 2, 100)]);                   // 5 -> 3
        m.GeriAl(m.Son("urunler")!.HareketId);    // düzeltme (-5) geri: 3 + 5
        Assert.Equal(8, m.Getir(id).Stok);
    }

    [Fact]
    public void GeriAl_fiyat_degistiren_girisi_fiyatla_birlikte_geri_alir()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        m.MalGirisi(id, 4, 150);
        m.GeriAl(m.Son("urunler")!.HareketId);
        Assert.Equal((0L, 100L), (m.Getir(id).Stok, m.Getir(id).SatisKurus));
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

    [Fact]
    public void AdaGoreAra_i_g_s_yazim_farkini_yok_sayar()
    {
        var m = Yeni(); m.YeniUrun(null, "IŞIK LAMBASI", 1); m.YeniUrun(null, "LEĞEN", 1); m.YeniUrun(null, "ROSE LEGEN", 1);
        Assert.Single(m.AdaGoreAra("işık"));
        Assert.Single(m.AdaGoreAra("lambasi"));
        Assert.Contains(m.AdaGoreAra("legen"), u => u.Ad == "LEĞEN");
        Assert.Contains(m.AdaGoreAra("leğen"), u => u.Ad == "ROSE LEGEN");
    }

    [Fact]
    public void Satis_ve_giris_barkod_buyuklugundeki_adedi_reddeder()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        Assert.Equal("Adet çok büyük", Assert.Throws<MagazaHatasi>(() => m.FisKaydet([new(id, 128699120035539, 100)])).Message);
        Assert.Equal("Adet çok büyük", Assert.Throws<MagazaHatasi>(() => m.MalGirisi(id, 100001, null)).Message);
        Assert.Equal(100000, m.MalGirisi(id, 100000, null));
    }

    [Fact]
    public void Duzenle_buyuk_stoku_sadece_degisirse_reddeder()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
        Assert.Throws<MagazaHatasi>(() => m.Duzenle(id, "1", "A", 100, 8699120035539, false, null));
        Assert.Throws<MagazaHatasi>(() => m.Duzenle(id, "1", "A", 100, -100001, false, null));
        m.MalGirisi(id, 100000, null); m.MalGirisi(id, 100000, null);   // aktarımdan gelmiş gibi saçma stok: 200000
        m.Duzenle(id, "1", "B", 100, 200000, false, null);                    // stok aynı: diğer alanlar kaydedilir
        m.Duzenle(id, "1", "B", 100, 5, false, null);                         // aşağı düzeltilebilir
        Assert.Equal(("B", 5L), (m.Getir(id).Ad, m.Getir(id).Stok));
    }

    [Fact]
    public void YeniUrun_alis_fiyatini_kaydeder()
    {
        var m = Yeni();
        Assert.Equal(9000, m.Getir(m.YeniUrun("1", "A", 18000, 9000)).AlisKurus);
        Assert.Null(m.Getir(m.YeniUrun("2", "B", 18000)).AlisKurus);
    }

    [Fact]
    public void MalGirisi_alis_fiyatini_gunceller_geri_alinca_eskiye_doner()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 18000, 9000);
        m.MalGirisi(id, 5, null, 9500);
        Assert.Equal(9500, m.Getir(id).AlisKurus);
        m.GeriAl(m.Son("urunler")!.HareketId);
        Assert.Equal((9000L, 0L), (m.Getir(id).AlisKurus!.Value, m.Getir(id).Stok));
    }

    [Fact]
    public void MalGirisi_alissiz_urune_alis_yazilir_geri_alinca_bos_olur()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 1000);
        m.MalGirisi(id, 3, null, 800);
        Assert.Equal(800, m.Getir(id).AlisKurus);
        m.GeriAl(m.Son("urunler")!.HareketId);
        Assert.Null(m.Getir(id).AlisKurus);
        Assert.Equal(0, m.Getir(id).Stok);
    }

    [Fact]
    public void Duzenle_alis_fiyatini_degistirir_eksiyi_reddeder()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 100, 50);
        m.Duzenle(id, "1", "A", 100, 0, false, alisKurus: 7000);
        Assert.Equal(7000, m.Getir(id).AlisKurus);
        Assert.Equal("Fiyat eksi olamaz", Assert.Throws<MagazaHatasi>(() => m.Duzenle(id, "1", "A", 100, 0, false, alisKurus: -1)).Message);
    }

    [Fact]
    public void FisKaydet_tum_satirlari_yazar_stoklari_duser()
    {
        var m = Yeni(); var a = m.YeniUrun("1", "A", 1500); var b = m.YeniUrun("2", "B", 700);
        m.MalGirisi(a, 5, null); m.MalGirisi(b, 3, null);
        m.FisKaydet([new(a, 2, 1500), new(b, 1, 700)]);
        Assert.Equal((3L, 2L), (m.Getir(a).Stok, m.Getir(b).Stok));
        var s = m.Son("satis")!;
        Assert.Equal((2L, 3700L), (s.FisSatir!.Value, s.FisToplamKurus!.Value));
    }

    [Fact]
    public void FisKaydet_bir_satir_gecersizse_hicbiri_yazilmaz()
    {
        var m = Yeni(); var a = m.YeniUrun("1", "A", 100); var b = m.YeniUrun("2", "B", 100);
        m.MalGirisi(a, 5, null);
        m.Duzenle(b, "2", "B", 100, 0, pasif: true, null);
        Assert.Throws<MagazaHatasi>(() => m.FisKaydet([new(a, 2, 100), new(b, 1, 100)]));
        Assert.Equal(5, m.Getir(a).Stok);
        Assert.Null(m.Son("satis"));
    }

    [Fact]
    public void FisKaydet_bos_listeyi_reddeder()
    {
        Assert.Equal("Satış listesi boş", Assert.Throws<MagazaHatasi>(() => Yeni().FisKaydet([])).Message);
    }

    [Fact]
    public void FisKaydet_null_listeyi_reddeder()
    {
        var m = Yeni();
        Assert.Throws<MagazaHatasi>(() => m.FisKaydet(null!));
        Assert.Throws<MagazaHatasi>(() => m.FisKaydet([null!]));
    }

    [Fact]
    public void FisKaydet_satis_anindaki_alis_fiyatini_yazar()
    {
        var c = Db.Ac("Data Source=:memory:"); Db.SemaOlustur(c); var m = new Magaza(c);
        var id = m.YeniUrun("1", "A", 1500, 900);
        m.FisKaydet([new(id, 1, 1500)]);
        m.Duzenle(id, "1", "A", 1500, -1, false, 1200);
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT alis_kurus FROM hareket WHERE tur='satis'";
        Assert.Equal(900L, (long)cmd.ExecuteScalar()!);
    }

    [Fact]
    public void GeriAl_fisin_tum_satirlarini_iptal_eder()
    {
        var m = Yeni(); var a = m.YeniUrun("1", "A", 100); var b = m.YeniUrun("2", "B", 100);
        m.MalGirisi(a, 5, null); m.MalGirisi(b, 3, null);
        m.FisKaydet([new(a, 2, 100), new(b, 1, 100)]);
        m.GeriAl(m.Son("satis")!.HareketId);
        Assert.Equal((5L, 3L), (m.Getir(a).Stok, m.Getir(b).Stok));
        Assert.True(m.Son("satis")!.Iptal);
    }

    [Fact]
    public void GeriAl_eski_fisi_reddeder_fis_idsiz_eski_satisi_alir()
    {
        var c = Db.Ac("Data Source=:memory:"); Db.SemaOlustur(c); var m = new Magaza(c);
        var id = m.YeniUrun("1", "A", 100); m.MalGirisi(id, 5, null);
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = $"""
                INSERT INTO hareket (tarih, urun_id, tur, adet, birim_kurus) VALUES ('2026-01-01 10:00:00', {id}, 'satis', 2, 100);
                UPDATE urun SET stok = stok - 2 WHERE id={id};
                """;
            cmd.ExecuteNonQuery();
        }
        m.GeriAl(m.Son("satis")!.HareketId);
        Assert.Equal(5, m.Getir(id).Stok);
        m.FisKaydet([new(id, 1, 100)]); var ilk = m.Son("satis")!.HareketId;
        m.FisKaydet([new(id, 1, 100)]);
        Assert.Throws<MagazaHatasi>(() => m.GeriAl(ilk));
    }
    [Fact]
    public void SatisRaporu_gunlere_boler_iptali_saymaz()
    {
        var c = Db.Ac("Data Source=:memory:"); Db.SemaOlustur(c); var m = new Magaza(c);
        var id = m.YeniUrun("1", "A", 100, 60);
        var eski = m.FisKaydet([new(id, 2, 100), new(id, 1, 50)]);
        m.FisKaydet([new(id, 3, 100)]);
        m.FisKaydet([new(id, 9, 100)]);
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = $"UPDATE hareket SET tarih='2026-11-30 23:59:00' WHERE fis_id={eski}";
            cmd.ExecuteNonQuery();
        }
        m.GeriAl(m.Son("satis")!.HareketId);
        var r = m.SatisRaporu();
        Assert.Equal(2, r.Count);
        Assert.Equal(new GunToplam(DateTime.Now.ToString("yyyy-MM-dd"), 300, 120, 0, 0, 0), r[0]);
        Assert.Equal(new GunToplam("2026-11-30", 250, 70, 0, 0, 0), r[1]);
    }

    [Fact]
    public void SatisRaporu_kar_satis_anindaki_alisla_hesaplanir()
    {
        var m = Yeni(); var id = m.YeniUrun("1", "A", 1500, 1000);
        m.FisKaydet([new(id, 2, 1500)]);
        Assert.Equal(1000, m.SatisRaporu()[0].KarKurus);
        m.Duzenle(id, "1", "A", 1500, -2, false, 1400);
        Assert.Equal(1000, m.SatisRaporu()[0].KarKurus);
    }

    [Fact]
    public void SatisRaporu_alissiz_satirlari_sayar()
    {
        var m = Yeni(); var a = m.YeniUrun("1", "A", 700); var b = m.YeniUrun("2", "B", 500, 300);
        m.FisKaydet([new(a, 1, 700), new(b, 1, 500)]);
        var g = m.SatisRaporu()[0];
        Assert.Equal((1200L, 900L, 1L), (g.SatisKurus, g.KarKurus, g.AlissizSatir));
    }

    [Fact]
    public void YeniMusteri_ad_bos_reddedilir()
    {
        var m = Yeni();
        Assert.Throws<MagazaHatasi>(() => m.YeniMusteri("  ", null));
    }

    [Fact]
    public void MusteriAra_ad_turkce_ve_telefon_rakamla()
    {
        var m = Yeni(); m.YeniMusteri("Işık Yılmaz", "0532 111 22 33");
        Assert.Single(m.MusteriAra("ışık"));
        Assert.Single(m.MusteriAra("1112233"));
        Assert.Empty(m.MusteriAra(""));
    }

    [Fact]
    public void FisKaydet_veresiye_borca_yazilir_stok_duser()
    {
        var m = Yeni(); var u = m.YeniUrun("1", "A", 1000); m.MalGirisi(u, 5, null);
        var mId = m.YeniMusteri("Işık Yılmaz", null);
        m.FisKaydet([new(u, 2, 1000)], mId);
        Assert.Equal(2000, m.MusteriAra("ışık")[0].BorcKurus);
        Assert.Equal(3, m.Getir(u).Stok);
        m.FisKaydet([new(u, 1, 1000)]);
        Assert.Equal(2000, m.MusteriAra("ışık")[0].BorcKurus);
    }

    [Fact]
    public void FisKaydet_olmayan_musteri_reddedilir()
    {
        var m = Yeni(); var u = m.YeniUrun("1", "A", 1000); m.MalGirisi(u, 5, null);
        Assert.Throws<MagazaHatasi>(() => m.FisKaydet([new(u, 1, 1000)], 999));
        Assert.Equal(5, m.Getir(u).Stok);
    }

    static string Bugun(int gun = 0) => DateTime.Now.AddDays(gun).ToString("yyyy-MM-dd");

    [Fact]
    public void OdemeAl_fazla_sifir_eksi_reddedilir()
    {
        var m = Yeni(); var mId = m.YeniMusteri("A", null);
        m.AcilisBorcu(mId, 2000, null, null);
        Assert.Throws<MagazaHatasi>(() => m.OdemeAl(mId, 2001));
        Assert.Throws<MagazaHatasi>(() => m.OdemeAl(mId, 0));
        Assert.Throws<MagazaHatasi>(() => m.OdemeAl(mId, -5));
        m.OdemeAl(mId, 2000);
        Assert.Equal(0, m.MusteriDetay(mId).BorcKurus);
    }

    [Fact]
    public void AcilisBorcu_bozuk_ve_ileri_tarih_reddedilir()
    {
        var m = Yeni(); var mId = m.YeniMusteri("A", null);
        Assert.Throws<MagazaHatasi>(() => m.AcilisBorcu(mId, 100, "2026-13-01", null));
        Assert.Throws<MagazaHatasi>(() => m.AcilisBorcu(mId, 100, "abc", null));
        Assert.Throws<MagazaHatasi>(() => m.AcilisBorcu(mId, 100, Bugun(1), null));
        m.AcilisBorcu(mId, 100, "2026-01-15", "eski defter");
        var s = Assert.Single(m.MusteriDetay(mId).Satirlar);
        Assert.Equal(("2026-01-15 00:00:00", "acilis", "eski defter"), (s.Tarih, s.Tur, s.Aciklama));
    }

    [Fact]
    public void BorcTarihi_odeme_en_eski_kalemden_duser()
    {
        var m = Yeni(); var mId = m.YeniMusteri("A", null);
        m.AcilisBorcu(mId, 1000, "2026-01-01", null);
        m.AcilisBorcu(mId, 500, "2026-02-01", null);
        Assert.StartsWith("2026-01-01", m.MusteriDetay(mId).BorcTarihi);
        m.OdemeAl(mId, 1000);
        Assert.StartsWith("2026-02-01", m.MusteriDetay(mId).BorcTarihi);
        m.OdemeAl(mId, 500);
        var d = m.MusteriDetay(mId);
        Assert.Null(d.BorcTarihi);
        Assert.Equal(0, d.BorcKurus);
    }

    [Fact]
    public void BorcListesi_en_eski_borc_ustte_borcsuz_altta()
    {
        var m = Yeni();
        var a = m.YeniMusteri("A", null); var b = m.YeniMusteri("B", null); m.YeniMusteri("C", null);
        m.AcilisBorcu(a, 100, "2026-03-01", null);
        m.AcilisBorcu(b, 100, "2026-01-01", null);
        Assert.Equal(["B", "A", "C"], m.BorcListesi().Select(x => x.Ad));
        Assert.StartsWith("2026-03-01", m.MusteriAra("A")[0].BorcTarihi);
    }

    [Fact]
    public void BorcIptal_odemeyi_geri_alir_ikinci_kez_reddedilir()
    {
        var m = Yeni(); var mId = m.YeniMusteri("A", null);
        m.AcilisBorcu(mId, 1000, null, null);
        var o = m.OdemeAl(mId, 400);
        Assert.Equal(600, m.MusteriDetay(mId).BorcKurus);
        m.BorcIptal(o);
        var d = m.MusteriDetay(mId);
        Assert.Equal(1000, d.BorcKurus);
        Assert.DoesNotContain(d.Satirlar, s => s.Tur == "odeme");
        Assert.Throws<MagazaHatasi>(() => m.BorcIptal(o));
        Assert.Throws<MagazaHatasi>(() => m.BorcIptal(999));
    }

    [Fact]
    public void VeresiyeIptal_eski_fis_stok_ve_borc_geri_gelir()
    {
        var m = Yeni(); var u1 = m.YeniUrun("1", "A", 1000); var u2 = m.YeniUrun("2", "B", 300);
        m.MalGirisi(u1, 5, null); m.MalGirisi(u2, 5, null);
        var mId = m.YeniMusteri("A", null);
        var fis = m.FisKaydet([new(u1, 2, 1000), new(u2, 1, 300)], mId);
        var normal = m.FisKaydet([new(u1, 1, 1000)]);
        m.VeresiyeIptal(fis);
        Assert.Equal((4L, 5L), (m.Getir(u1).Stok, m.Getir(u2).Stok));
        Assert.Equal(0, m.MusteriDetay(mId).BorcKurus);
        Assert.Equal(1000, m.SatisRaporu()[0].SatisKurus);
        Assert.Throws<MagazaHatasi>(() => m.VeresiyeIptal(fis));
        Assert.Throws<MagazaHatasi>(() => m.VeresiyeIptal(normal));
        Assert.Equal(4, m.Getir(u1).Stok);
    }

    [Fact]
    public void GeriAl_ve_VeresiyeIptal_ayni_fise_stoku_bir_kez_iade_eder()
    {
        foreach (var once in new[] { true, false })
        {
            var m = Yeni(); var u = m.YeniUrun("1", "A", 1000); m.MalGirisi(u, 5, null);
            var fis = m.FisKaydet([new(u, 2, 1000)], m.YeniMusteri("A", null));
            if (once) { m.GeriAl(fis); Assert.Throws<MagazaHatasi>(() => m.VeresiyeIptal(fis)); }
            else { m.VeresiyeIptal(fis); Assert.Throws<MagazaHatasi>(() => m.GeriAl(fis)); }
            Assert.Equal(5, m.Getir(u).Stok);
        }
    }

    [Fact]
    public void GeriAl_veresiye_borctan_duser()
    {
        var m = Yeni(); var u = m.YeniUrun("1", "A", 1000); var mId = m.YeniMusteri("A", null);
        var fis = m.FisKaydet([new(u, 2, 1000)], mId);
        m.GeriAl(fis);
        var d = m.MusteriDetay(mId);
        Assert.Equal(0, d.BorcKurus);
        Assert.Empty(d.Satirlar);
    }

    [Fact]
    public void MusteriDetay_satirlari_tarih_sirasiyla()
    {
        var m = Yeni(); var u1 = m.YeniUrun("1", "A", 1000); var u2 = m.YeniUrun("2", "B", 300);
        var mId = m.YeniMusteri("A", null);
        m.AcilisBorcu(mId, 500, "2026-01-01", null);
        var fis = m.FisKaydet([new(u1, 2, 1000), new(u2, 1, 300)], mId);
        m.OdemeAl(mId, 100);
        var d = m.MusteriDetay(mId);
        Assert.Equal(["acilis", "veresiye", "veresiye", "odeme"], d.Satirlar.Select(s => s.Tur));
        Assert.Equal(("A", 2L, 2000L, fis), (d.Satirlar[1].UrunAd, d.Satirlar[1].Adet!.Value, d.Satirlar[1].TutarKurus, d.Satirlar[1].FisId!.Value));
        Assert.Equal(("B", 1L), (d.Satirlar[2].UrunAd, d.Satirlar[2].Adet!.Value));
        Assert.NotNull(d.Satirlar[3].BorcId);
        Assert.Equal(2700, d.BorcKurus);
    }

    [Fact]
    public void SatisRaporu_veresiye_ve_tahsilat_ayri()
    {
        var c = Db.Ac("Data Source=:memory:"); Db.SemaOlustur(c); var m = new Magaza(c);
        var u = m.YeniUrun("1", "A", 100); var mId = m.YeniMusteri("A", null);
        m.FisKaydet([new(u, 1, 1000)]);
        m.FisKaydet([new(u, 1, 500)], mId);
        m.OdemeAl(mId, 200);
        var eski = m.OdemeAl(mId, 200);
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = $"UPDATE borc SET tarih='2026-11-30 10:00:00' WHERE id={eski}";
            cmd.ExecuteNonQuery();
        }
        var r = m.SatisRaporu();
        Assert.Equal(2, r.Count);
        Assert.Equal((Bugun(), 1500L, 500L, 200L), (r[0].Gun, r[0].SatisKurus, r[0].VeresiyeKurus, r[0].TahsilatKurus));
        Assert.Equal(("2026-11-30", 0L, 0L, 200L), (r[1].Gun, r[1].SatisKurus, r[1].VeresiyeKurus, r[1].TahsilatKurus));
    }
}
