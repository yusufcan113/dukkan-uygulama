using Dukkan;
using Xunit;

namespace Dukkan.Tests;

public class DbTests
{
    [Fact]
    public void SemaOlustur_eski_veritabanina_sutun_ekler_ve_tekrar_calisir()
    {
        using var c = Db.Ac("Data Source=:memory:");
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE urun (
                  id INTEGER PRIMARY KEY,
                  barkod TEXT NULL,
                  ad TEXT NOT NULL,
                  ad_arama TEXT NOT NULL,
                  satis_kurus INTEGER NOT NULL,
                  alis_kurus INTEGER NULL,
                  stok INTEGER NOT NULL,
                  pasif INTEGER NOT NULL DEFAULT 0,
                  eski_kod TEXT NULL
                );
                CREATE TABLE hareket (
                  id INTEGER PRIMARY KEY,
                  tarih TEXT NOT NULL,
                  urun_id INTEGER NOT NULL REFERENCES urun(id),
                  tur TEXT NOT NULL CHECK (tur IN ('satis','giris','duzeltme')),
                  adet INTEGER NULL,
                  birim_kurus INTEGER NULL,
                  eski_stok INTEGER NULL,
                  yeni_stok INTEGER NULL,
                  eski_fiyat_kurus INTEGER NULL,
                  yeni_fiyat_kurus INTEGER NULL,
                  iptal_tarih TEXT NULL
                );
                INSERT INTO urun (id, ad, ad_arama, satis_kurus, stok) VALUES (1, 'Kalem', 'kalem', 500, 10);
                INSERT INTO hareket (tarih, urun_id, tur, adet, birim_kurus) VALUES ('2026-12-01 10:00:00', 1, 'satis', 1, 500);
                """;
            cmd.ExecuteNonQuery();
        }

        Db.SemaOlustur(c);
        Db.SemaOlustur(c);

        var sutunlar = new List<string>();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(hareket)";
            using var r = cmd.ExecuteReader();
            while (r.Read()) sutunlar.Add(r.GetString(1));
        }
        Assert.Contains("fis_id", sutunlar);
        Assert.Contains("alis_kurus", sutunlar);
        Assert.Contains("eski_alis_kurus", sutunlar);
        Assert.Contains("yeni_alis_kurus", sutunlar);
        Assert.Contains("musteri_id", sutunlar);

        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM hareket";
            Assert.Equal(1L, (long)cmd.ExecuteScalar()!);
        }
    }
}
