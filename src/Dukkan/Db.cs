using Microsoft.Data.Sqlite;

namespace Dukkan;

public static class Db
{
    public static SqliteConnection Ac(string baglantiMetni)
    {
        var c = new SqliteConnection(baglantiMetni);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys=ON";
        cmd.ExecuteNonQuery();
        return c;
    }

    public static void SemaOlustur(SqliteConnection c)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS urun (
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
            CREATE INDEX IF NOT EXISTS ix_urun_barkod ON urun(barkod);
            CREATE TABLE IF NOT EXISTS hareket (
              id INTEGER PRIMARY KEY,
              tarih TEXT NOT NULL,              -- yerel saat, 'yyyy-MM-dd HH:mm:ss'
              urun_id INTEGER NOT NULL REFERENCES urun(id),
              tur TEXT NOT NULL CHECK (tur IN ('satis','giris','duzeltme')),
              adet INTEGER NULL,                -- satis, giris
              birim_kurus INTEGER NULL,         -- satis
              eski_stok INTEGER NULL,           -- duzeltme
              yeni_stok INTEGER NULL,           -- duzeltme
              eski_fiyat_kurus INTEGER NULL,    -- giris ile fiyat değiştiyse
              yeni_fiyat_kurus INTEGER NULL,
              iptal_tarih TEXT NULL,
              fis_id INTEGER NULL,              -- aynı sepetteki satışlar
              alis_kurus INTEGER NULL,          -- satis: o anki alış fiyatı
              eski_alis_kurus INTEGER NULL,     -- giris ile alış değiştiyse
              yeni_alis_kurus INTEGER NULL,
              musteri_id INTEGER NULL           -- satis: veresiye ise müşteri
            );
            CREATE TABLE IF NOT EXISTS musteri (
              id INTEGER PRIMARY KEY,
              ad TEXT NOT NULL,
              ad_arama TEXT NOT NULL,
              telefon TEXT NULL,
              olusturma TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS borc (
              id INTEGER PRIMARY KEY,
              tarih TEXT NOT NULL,
              musteri_id INTEGER NOT NULL REFERENCES musteri(id),
              tur TEXT NOT NULL CHECK (tur IN ('acilis','odeme')),
              tutar_kurus INTEGER NOT NULL CHECK (tutar_kurus > 0),
              aciklama TEXT NULL,
              iptal_tarih TEXT NULL
            );
            """;
        cmd.ExecuteNonQuery();

        // Eski veritabanlarında CREATE TABLE IF NOT EXISTS sütun eklemez.
        var mevcut = new HashSet<string>();
        cmd.CommandText = "PRAGMA table_info(hareket)";
        using (var r = cmd.ExecuteReader())
            while (r.Read()) mevcut.Add(r.GetString(1));
        foreach (var sutun in new[] { "fis_id", "alis_kurus", "eski_alis_kurus", "yeni_alis_kurus", "musteri_id" })
        {
            if (mevcut.Contains(sutun)) continue;
            cmd.CommandText = $"ALTER TABLE hareket ADD COLUMN {sutun} INTEGER NULL";
            cmd.ExecuteNonQuery();
        }
        // Borç listesi müşteri başına hareketi tarar; indexsiz bir yıllık veride ~2 sn kasa kilitlenir.
        cmd.CommandText = "CREATE INDEX IF NOT EXISTS ix_hareket_musteri ON hareket(musteri_id)";
        cmd.ExecuteNonQuery();
    }
}
