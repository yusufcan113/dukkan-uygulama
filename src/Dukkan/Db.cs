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
              iptal_tarih TEXT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }
}
