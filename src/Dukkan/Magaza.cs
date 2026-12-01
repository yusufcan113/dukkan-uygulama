using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Dukkan;

public record Urun(long Id, string? Barkod, string Ad, long SatisKurus, long? AlisKurus, long Stok, bool Pasif);

public class MagazaHatasi(string mesaj) : Exception(mesaj);

public class Magaza(SqliteConnection c)
{
    readonly object _kilit = new();
    const string Kolonlar = "id, barkod, ad, satis_kurus, alis_kurus, stok, pasif";

    static Urun Oku(SqliteDataReader r) => new(
        r.GetInt64(0),
        r.IsDBNull(1) ? null : r.GetString(1),
        r.GetString(2),
        r.GetInt64(3),
        r.IsDBNull(4) ? null : r.GetInt64(4),
        r.GetInt64(5),
        r.GetInt64(6) != 0);

    List<Urun> Liste(string sql, Action<SqliteCommand> param)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        param(cmd);
        using var r = cmd.ExecuteReader();
        var sonuc = new List<Urun>();
        while (r.Read()) sonuc.Add(Oku(r));
        return sonuc;
    }

    public List<Urun> AdaGoreAra(string metin, int limit = 50)
    {
        lock (_kilit)
        {
            var n = Metin.Normalize(metin ?? "");
            if (n.Length == 0) return [];
            return Liste(
                $"SELECT {Kolonlar} FROM urun WHERE pasif=0 AND ad_arama LIKE @p ESCAPE '\\' ORDER BY ad LIMIT @l",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@p", "%" + Metin.LikeKacis(n) + "%");
                    cmd.Parameters.AddWithValue("@l", limit);
                });
        }
    }

    public List<Urun> BarkodlaBul(string barkod)
    {
        lock (_kilit)
            return Liste($"SELECT {Kolonlar} FROM urun WHERE barkod=@b ORDER BY ad",
                cmd => cmd.Parameters.AddWithValue("@b", (barkod ?? "").Trim()));
    }

    public Urun Getir(long id)
    {
        lock (_kilit)
        {
            var l = Liste($"SELECT {Kolonlar} FROM urun WHERE id=@i", cmd => cmd.Parameters.AddWithValue("@i", id));
            return l.Count > 0 ? l[0] : throw new MagazaHatasi("Ürün bulunamadı");
        }
    }

    static string AdiDogrula(string? ad, long satisKurus)
    {
        ad = (ad ?? "").Trim();
        if (ad.Length == 0) throw new MagazaHatasi("Ürün adı boş olamaz");
        if (satisKurus < 0) throw new MagazaHatasi("Fiyat eksi olamaz");
        return ad;
    }

    static object BarkodDeger(string? barkod) =>
        string.IsNullOrWhiteSpace(barkod) ? DBNull.Value : barkod.Trim();

    static string Simdi() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    void Calistir(SqliteTransaction tx, string sql, params (string Ad, object? Deger)[] p)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (ad, deger) in p) cmd.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public long YeniUrun(string? barkod, string ad, long satisKurus)
    {
        lock (_kilit)
        {
            ad = AdiDogrula(ad, satisKurus);
            using var cmd = c.CreateCommand();
            cmd.CommandText = """
                INSERT INTO urun (barkod, ad, ad_arama, satis_kurus, stok, pasif)
                VALUES (@b, @ad, @arama, @s, 0, 0);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("@b", BarkodDeger(barkod));
            cmd.Parameters.AddWithValue("@ad", ad);
            cmd.Parameters.AddWithValue("@arama", Metin.Normalize(ad));
            cmd.Parameters.AddWithValue("@s", satisKurus);
            return (long)cmd.ExecuteScalar()!;
        }
    }

    public long SatisYap(long urunId, long adet, long birimKurus)
    {
        lock (_kilit)
        {
            if (adet < 1) throw new MagazaHatasi("Adet en az 1 olmalı");
            if (birimKurus < 0) throw new MagazaHatasi("Fiyat eksi olamaz");
            var u = Getir(urunId);
            if (u.Pasif) throw new MagazaHatasi("Bu ürün pasif");
            using var tx = c.BeginTransaction();
            Calistir(tx, "INSERT INTO hareket (tarih, urun_id, tur, adet, birim_kurus) VALUES (@t, @u, 'satis', @a, @b)",
                ("@t", Simdi()), ("@u", urunId), ("@a", adet), ("@b", birimKurus));
            Calistir(tx, "UPDATE urun SET stok = stok - @a WHERE id=@u", ("@a", adet), ("@u", urunId));
            tx.Commit();
            return u.Stok - adet;
        }
    }

    public long MalGirisi(long urunId, long adet, long? yeniFiyatKurus)
    {
        lock (_kilit)
        {
            if (adet < 1) throw new MagazaHatasi("Adet en az 1 olmalı");
            if (yeniFiyatKurus < 0) throw new MagazaHatasi("Fiyat eksi olamaz");
            var u = Getir(urunId);
            var fiyatDegisti = yeniFiyatKurus.HasValue && yeniFiyatKurus.Value != u.SatisKurus;
            using var tx = c.BeginTransaction();
            Calistir(tx, "INSERT INTO hareket (tarih, urun_id, tur, adet, eski_fiyat_kurus, yeni_fiyat_kurus) VALUES (@t, @u, 'giris', @a, @ef, @yf)",
                ("@t", Simdi()), ("@u", urunId), ("@a", adet),
                ("@ef", fiyatDegisti ? u.SatisKurus : null), ("@yf", fiyatDegisti ? yeniFiyatKurus : null));
            Calistir(tx, "UPDATE urun SET stok = stok + @a, satis_kurus = @s WHERE id=@u",
                ("@a", adet), ("@s", fiyatDegisti ? yeniFiyatKurus : u.SatisKurus), ("@u", urunId));
            tx.Commit();
            return u.Stok + adet;
        }
    }

    public void Duzenle(long urunId, string? barkod, string ad, long satisKurus, long stok, bool pasif)
    {
        lock (_kilit)
        {
            ad = AdiDogrula(ad, satisKurus);
            var u = Getir(urunId);
            using var tx = c.BeginTransaction();
            if (stok != u.Stok)
                Calistir(tx, "INSERT INTO hareket (tarih, urun_id, tur, eski_stok, yeni_stok) VALUES (@t, @u, 'duzeltme', @e, @y)",
                    ("@t", Simdi()), ("@u", urunId), ("@e", u.Stok), ("@y", stok));
            Calistir(tx, "UPDATE urun SET barkod=@b, ad=@ad, ad_arama=@arama, satis_kurus=@s, stok=@st, pasif=@p WHERE id=@u",
                ("@b", BarkodDeger(barkod)), ("@ad", ad), ("@arama", Metin.Normalize(ad)),
                ("@s", satisKurus), ("@st", stok), ("@p", pasif ? 1 : 0), ("@u", urunId));
            tx.Commit();
        }
    }
}
