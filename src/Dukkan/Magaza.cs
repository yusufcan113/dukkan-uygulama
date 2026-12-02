using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Dukkan;

public record Urun(long Id, string? Barkod, string Ad, long SatisKurus, long? AlisKurus, long Stok, bool Pasif);

public record SonIslem(long HareketId, string Tur, string UrunAd, long? Adet, long? BirimKurus, long? EskiStok, long? YeniStok, string Tarih, bool Iptal, long? FisSatir, long? FisToplamKurus);

public record FisSatiri(long UrunId, long Adet, long BirimKurus);

public record FisKalemi(string Ad, long Adet, long BirimKurus);

public record Musteri(long Id, string Ad, string? Telefon);

public record MusteriOzet(long Id, string Ad, string? Telefon, long BorcKurus, string? BorcTarihi);

public record GunToplam(string Gun, long SatisKurus, long KarKurus, long AlissizSatir, long VeresiyeKurus, long TahsilatKurus);

public record DetaySatiri(string Tarih, string Tur, long? BorcId, long? FisId, string? UrunAd, long? Adet, long TutarKurus, string? Aciklama);

public record MusteriDetayi(Musteri Musteri, long BorcKurus, string? BorcTarihi, List<DetaySatiri> Satirlar);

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
            var (kosul, desenler) = KelimeAramasi(metin ?? "");
            // Boş metin: ilk ürünler (ÜRÜNLER sekmesi boşken gösterilir).
            return Liste(
                $"SELECT {Kolonlar} FROM urun WHERE pasif=0{(desenler.Length > 0 ? " AND " + kosul : "")} ORDER BY ad LIMIT @l",
                cmd =>
                {
                    DesenleriEkle(cmd, desenler);
                    cmd.Parameters.AddWithValue("@l", limit);
                });
        }
    }

    // Her kelime ad_arama içinde, sırası önemsiz: "titiz fırça" -> "TİTİZ WC FIRÇA".
    static (string Kosul, string[] Desenler) KelimeAramasi(string metin)
    {
        var k = Metin.Normalize(metin).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return (string.Join(" AND ", k.Select((_, i) => $"ad_arama LIKE @p{i} ESCAPE '\\'")),
                k.Select(x => "%" + Metin.LikeKacis(x) + "%").ToArray());
    }

    static void DesenleriEkle(SqliteCommand cmd, string[] desenler)
    {
        for (int i = 0; i < desenler.Length; i++) cmd.Parameters.AddWithValue("@p" + i, desenler[i]);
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

    // Adet alanına okutulan barkod (ör. 8699120035539) adet sanılmasın.
    const long AzamiAdet = 100000;

    static void AlisDogrula(long? alisKurus)
    {
        if (alisKurus < 0) throw new MagazaHatasi("Fiyat eksi olamaz");
    }

    static void AdetDogrula(long adet)
    {
        if (adet < 1) throw new MagazaHatasi("Adet en az 1 olmalı");
        if (adet > AzamiAdet) throw new MagazaHatasi("Adet çok büyük");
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

    public long YeniUrun(string? barkod, string ad, long satisKurus, long? alisKurus = null)
    {
        lock (_kilit)
        {
            ad = AdiDogrula(ad, satisKurus);
            AlisDogrula(alisKurus);
            using var cmd = c.CreateCommand();
            cmd.CommandText = """
                INSERT INTO urun (barkod, ad, ad_arama, satis_kurus, alis_kurus, stok, pasif)
                VALUES (@b, @ad, @arama, @s, @al, 0, 0);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("@b", BarkodDeger(barkod));
            cmd.Parameters.AddWithValue("@ad", ad);
            cmd.Parameters.AddWithValue("@arama", Metin.Normalize(ad));
            cmd.Parameters.AddWithValue("@s", satisKurus);
            cmd.Parameters.AddWithValue("@al", (object?)alisKurus ?? DBNull.Value);
            return (long)cmd.ExecuteScalar()!;
        }
    }

    public long FisKaydet(IReadOnlyList<FisSatiri> satirlar, long? musteriId = null)
    {
        lock (_kilit)
        {
            // API gövdesinde satirlar yoksa null gelir.
            if (satirlar is null || satirlar.Count == 0) throw new MagazaHatasi("Satış listesi boş");
            foreach (var s in satirlar)
            {
                if (s is null) throw new MagazaHatasi("Satış satırı boş");
                AdetDogrula(s.Adet);
                if (s.BirimKurus < 0) throw new MagazaHatasi("Fiyat eksi olamaz");
                if (Getir(s.UrunId).Pasif) throw new MagazaHatasi("Bu ürün pasif");
            }
            if (musteriId is { } mId) MusteriGetir(mId);
            using var tx = c.BeginTransaction();
            long? fisId = null;
            var t = Simdi(); // fişin bütün satırları aynı tarihi taşır
            foreach (var s in satirlar)
            {
                Calistir(tx, """
                    INSERT INTO hareket (tarih, urun_id, tur, adet, birim_kurus, alis_kurus, fis_id, musteri_id)
                    SELECT @t, id, 'satis', @a, @b, alis_kurus, @f, @m FROM urun WHERE id=@u
                    """,
                    ("@t", t), ("@u", s.UrunId), ("@a", s.Adet), ("@b", s.BirimKurus), ("@f", fisId), ("@m", musteriId));
                if (fisId is null)
                {
                    // fis_id = fişin ilk satırının id'si.
                    fisId = SonId(tx);
                    Calistir(tx, "UPDATE hareket SET fis_id=id WHERE id=@i", ("@i", fisId));
                }
                Calistir(tx, "UPDATE urun SET stok = stok - @a WHERE id=@u", ("@a", s.Adet), ("@u", s.UrunId));
            }
            tx.Commit();
            return fisId!.Value;
        }
    }

    public (string Tarih, List<FisKalemi> Kalemler) FisKalemleri(long fisId)
    {
        lock (_kilit)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = """
                SELECT h.tarih, u.ad, h.adet, h.birim_kurus FROM hareket h JOIN urun u ON u.id = h.urun_id
                WHERE h.fis_id=@f AND h.iptal_tarih IS NULL ORDER BY h.id
                """;
            cmd.Parameters.AddWithValue("@f", fisId);
            using var r = cmd.ExecuteReader();
            string? tarih = null;
            var kalemler = new List<FisKalemi>();
            while (r.Read())
            {
                tarih = r.GetString(0);
                kalemler.Add(new(r.GetString(1), r.GetInt64(2), r.GetInt64(3)));
            }
            return tarih is null ? throw new MagazaHatasi("Fiş bulunamadı") : (tarih, kalemler);
        }
    }

    long SonId(SqliteTransaction tx)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT last_insert_rowid()";
        return (long)cmd.ExecuteScalar()!;
    }

    public long MalGirisi(long urunId, long adet, long? yeniFiyatKurus, long? yeniAlisKurus = null)
    {
        lock (_kilit)
        {
            AdetDogrula(adet);
            if (yeniFiyatKurus < 0) throw new MagazaHatasi("Fiyat eksi olamaz");
            AlisDogrula(yeniAlisKurus);
            var u = Getir(urunId);
            var fiyatDegisti = yeniFiyatKurus.HasValue && yeniFiyatKurus.Value != u.SatisKurus;
            var alisDegisti = yeniAlisKurus.HasValue && yeniAlisKurus != u.AlisKurus;
            using var tx = c.BeginTransaction();
            Calistir(tx, "INSERT INTO hareket (tarih, urun_id, tur, adet, eski_fiyat_kurus, yeni_fiyat_kurus, eski_alis_kurus, yeni_alis_kurus) VALUES (@t, @u, 'giris', @a, @ef, @yf, @ea, @ya)",
                ("@t", Simdi()), ("@u", urunId), ("@a", adet),
                ("@ef", fiyatDegisti ? u.SatisKurus : null), ("@yf", fiyatDegisti ? yeniFiyatKurus : null),
                ("@ea", alisDegisti ? u.AlisKurus : null), ("@ya", alisDegisti ? yeniAlisKurus : null));
            Calistir(tx, "UPDATE urun SET stok = stok + @a, satis_kurus = @s, alis_kurus = @al WHERE id=@u",
                ("@a", adet), ("@s", fiyatDegisti ? yeniFiyatKurus : u.SatisKurus),
                ("@al", alisDegisti ? yeniAlisKurus : u.AlisKurus), ("@u", urunId));
            tx.Commit();
            return u.Stok + adet;
        }
    }

    public void Duzenle(long urunId, string? barkod, string ad, long satisKurus, long stok, bool pasif, long? alisKurus)
    {
        lock (_kilit)
        {
            ad = AdiDogrula(ad, satisKurus);
            AlisDogrula(alisKurus);
            var u = Getir(urunId);
            // Sadece değişen stok denetlenir: aktarılmış saçma stok düzeltilebilsin, diğer alanların kaydını engellemesin.
            if (stok != u.Stok && (stok > AzamiAdet || stok < -AzamiAdet)) throw new MagazaHatasi("Stok çok büyük");
            using var tx = c.BeginTransaction();
            if (stok != u.Stok)
                Calistir(tx, "INSERT INTO hareket (tarih, urun_id, tur, eski_stok, yeni_stok) VALUES (@t, @u, 'duzeltme', @e, @y)",
                    ("@t", Simdi()), ("@u", urunId), ("@e", u.Stok), ("@y", stok));
            Calistir(tx, "UPDATE urun SET barkod=@b, ad=@ad, ad_arama=@arama, satis_kurus=@s, alis_kurus=@al, stok=@st, pasif=@p WHERE id=@u",
                ("@b", BarkodDeger(barkod)), ("@ad", ad), ("@arama", Metin.Normalize(ad)),
                ("@s", satisKurus), ("@al", alisKurus), ("@st", stok), ("@p", pasif ? 1 : 0), ("@u", urunId));
            tx.Commit();
        }
    }

    static string SekmeTurleri(string sekme) => sekme switch
    {
        "satis" => "'satis'",
        "urunler" => "'giris','duzeltme'",
        _ => throw new MagazaHatasi("Bilinmeyen sekme")
    };

    static long? Lg(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetInt64(i);

    public SonIslem? Son(string sekme)
    {
        lock (_kilit)
        {
            var turler = SekmeTurleri(sekme);
            using var cmd = c.CreateCommand();
            cmd.CommandText = $"""
                SELECT h.id, h.tur, u.ad, h.adet, h.birim_kurus, h.eski_stok, h.yeni_stok, h.tarih, h.iptal_tarih,
                  CASE WHEN h.tur='satis' THEN (SELECT COUNT(*) FROM hareket f WHERE f.id=h.id OR f.fis_id=h.fis_id) END,
                  CASE WHEN h.tur='satis' THEN (SELECT SUM(f.adet * f.birim_kurus) FROM hareket f WHERE f.id=h.id OR f.fis_id=h.fis_id) END
                FROM hareket h JOIN urun u ON u.id = h.urun_id
                WHERE h.tur IN ({turler}) ORDER BY h.id DESC LIMIT 1
                """;
            using var r = cmd.ExecuteReader();
            return r.Read()
                ? new SonIslem(r.GetInt64(0), r.GetString(1), r.GetString(2), Lg(r, 3), Lg(r, 4), Lg(r, 5), Lg(r, 6), r.GetString(7), !r.IsDBNull(8), Lg(r, 9), Lg(r, 10))
                : null;
        }
    }

    public void GeriAl(long hareketId)
    {
        lock (_kilit)
        {
            const string Hata = "Sadece son işlem geri alınabilir";
            using var tx = c.BeginTransaction();
            long urunId, adet = 0, eskiStok = 0, yeniStok = 0, anahtar; string tur; long? eskiFiyat, eskiAlis; bool alisDegisti;
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = """
                    SELECT urun_id, tur, adet, eski_stok, yeni_stok, eski_fiyat_kurus, iptal_tarih,
                      CASE WHEN h.tur='satis'
                        THEN (SELECT COALESCE(fis_id, id) FROM hareket x WHERE x.tur='satis' ORDER BY id DESC LIMIT 1)
                        ELSE (SELECT MAX(id) FROM hareket x WHERE x.tur<>'satis') END AS son_anahtar,
                      eski_alis_kurus, yeni_alis_kurus, COALESCE(fis_id, id) AS anahtar
                    FROM hareket h WHERE id=@i
                    """;
                cmd.Parameters.AddWithValue("@i", hareketId);
                using var r = cmd.ExecuteReader();
                if (!r.Read() || !r.IsDBNull(6) || r.GetInt64(7) != r.GetInt64(10)) throw new MagazaHatasi(Hata);
                urunId = r.GetInt64(0); tur = r.GetString(1);
                adet = Lg(r, 2) ?? 0; eskiStok = Lg(r, 3) ?? 0; yeniStok = Lg(r, 4) ?? 0; eskiFiyat = Lg(r, 5); eskiAlis = Lg(r, 8); alisDegisti = !r.IsDBNull(9); anahtar = r.GetInt64(10);
            }
            if (tur == "satis")
                FisStokIade(tx, anahtar);
            else
                Calistir(tx, "UPDATE urun SET stok = stok + @f WHERE id=@u", ("@f", tur == "giris" ? -adet : -(yeniStok - eskiStok)), ("@u", urunId));
            if (tur == "giris" && eskiFiyat.HasValue)
                Calistir(tx, "UPDATE urun SET satis_kurus=@s WHERE id=@u", ("@s", eskiFiyat), ("@u", urunId));
            // eski_alis_kurus NULL olabilir (alışsız ürün); değişim yeni_alis_kurus ile anlaşılır.
            if (tur == "giris" && alisDegisti)
                Calistir(tx, "UPDATE urun SET alis_kurus=@a WHERE id=@u", ("@a", eskiAlis), ("@u", urunId));
            Calistir(tx, "UPDATE hareket SET iptal_tarih=@t WHERE COALESCE(fis_id, id)=@k", ("@t", Simdi()), ("@k", anahtar));
            tx.Commit();
        }
    }

    // Kilit altında: yedek sırasında satış yazılmasın.
    public string? Yedekle(string klasor)
    {
        lock (_kilit) return Yedek.Al(c, klasor, DateTime.Now);
    }

    // Fişin bütün satırları (fis_id'siz eski satışta yalnız kendisi): her ürün kendi adedi kadar stoka döner.
    void FisStokIade(SqliteTransaction tx, long anahtar) => Calistir(tx, """
        UPDATE urun SET stok = stok + (SELECT SUM(f.adet) FROM hareket f WHERE f.tur='satis' AND COALESCE(f.fis_id, f.id)=@k AND f.urun_id=urun.id)
        WHERE id IN (SELECT urun_id FROM hareket WHERE tur='satis' AND COALESCE(fis_id, id)=@k)
        """, ("@k", anahtar));

    public List<GunToplam> SatisRaporu()
    {
        lock (_kilit)
        {
            using var cmd = c.CreateCommand();
            // Kâr satış anındaki alış ile; alışsız satırın maliyeti 0 sayılır, AlissizSatir ile ayrıca bildirilir.
            // Satışsız ama ödemeli gün de listelensin: günler satış ve ödeme günlerinin birleşimi.
            cmd.CommandText = """
                WITH s AS (
                  SELECT substr(tarih,1,10) AS gun, SUM(adet * birim_kurus) AS satis,
                    SUM(adet * (birim_kurus - COALESCE(alis_kurus,0))) AS kar,
                    SUM(COALESCE(alis_kurus,0) = 0) AS alissiz,
                    SUM(CASE WHEN musteri_id IS NOT NULL THEN adet * birim_kurus ELSE 0 END) AS veresiye
                  FROM hareket WHERE tur='satis' AND iptal_tarih IS NULL GROUP BY gun),
                o AS (
                  SELECT substr(tarih,1,10) AS gun, SUM(tutar_kurus) AS tahsilat
                  FROM borc WHERE tur='odeme' AND iptal_tarih IS NULL GROUP BY gun)
                SELECT g.gun, COALESCE(s.satis,0), COALESCE(s.kar,0), COALESCE(s.alissiz,0), COALESCE(s.veresiye,0), COALESCE(o.tahsilat,0)
                FROM (SELECT gun FROM s UNION SELECT gun FROM o) g
                LEFT JOIN s ON s.gun = g.gun LEFT JOIN o ON o.gun = g.gun
                ORDER BY g.gun DESC
                """;
            using var r = cmd.ExecuteReader();
            var sonuc = new List<GunToplam>();
            while (r.Read()) sonuc.Add(new(r.GetString(0), r.GetInt64(1), r.GetInt64(2), r.GetInt64(3), r.GetInt64(4), r.GetInt64(5)));
            return sonuc;
        }
    }

    static (string Ad, object Telefon) MusteriDogrula(string? ad, string? telefon)
    {
        ad = (ad ?? "").Trim();
        if (ad.Length == 0) throw new MagazaHatasi("Müşteri adı boş olamaz");
        telefon = (telefon ?? "").Trim();
        return (ad, telefon.Length == 0 ? DBNull.Value : telefon);
    }

    Musteri MusteriGetir(long id)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, ad, telefon FROM musteri WHERE id=@i";
        cmd.Parameters.AddWithValue("@i", id);
        using var r = cmd.ExecuteReader();
        return r.Read()
            ? new Musteri(r.GetInt64(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2))
            : throw new MagazaHatasi("Müşteri bulunamadı");
    }

    // Borç saklanmaz: iptalsiz veresiye satışlar + açılış − ödeme.
    long Borc(long musteriId)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            SELECT COALESCE((SELECT SUM(adet * birim_kurus) FROM hareket WHERE tur='satis' AND musteri_id=@m AND iptal_tarih IS NULL), 0)
                 + COALESCE((SELECT SUM(CASE tur WHEN 'acilis' THEN tutar_kurus ELSE -tutar_kurus END) FROM borc WHERE musteri_id=@m AND iptal_tarih IS NULL), 0)
            """;
        cmd.Parameters.AddWithValue("@m", musteriId);
        return (long)cmd.ExecuteScalar()!;
    }

    public long YeniMusteri(string? ad, string? telefon)
    {
        lock (_kilit)
        {
            var (a, t) = MusteriDogrula(ad, telefon);
            using var cmd = c.CreateCommand();
            cmd.CommandText = """
                INSERT INTO musteri (ad, ad_arama, telefon, olusturma) VALUES (@ad, @arama, @tel, @t);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("@ad", a);
            cmd.Parameters.AddWithValue("@arama", Metin.Normalize(a));
            cmd.Parameters.AddWithValue("@tel", t);
            cmd.Parameters.AddWithValue("@t", Simdi());
            return (long)cmd.ExecuteScalar()!;
        }
    }

    public void MusteriDuzenle(long id, string? ad, string? telefon)
    {
        lock (_kilit)
        {
            var (a, t) = MusteriDogrula(ad, telefon);
            MusteriGetir(id);
            using var cmd = c.CreateCommand();
            cmd.CommandText = "UPDATE musteri SET ad=@ad, ad_arama=@arama, telefon=@tel WHERE id=@i";
            cmd.Parameters.AddWithValue("@ad", a);
            cmd.Parameters.AddWithValue("@arama", Metin.Normalize(a));
            cmd.Parameters.AddWithValue("@tel", t);
            cmd.Parameters.AddWithValue("@i", id);
            cmd.ExecuteNonQuery();
        }
    }

    public List<MusteriOzet> MusteriAra(string? q)
    {
        lock (_kilit)
        {
            q = (q ?? "").Trim();
            if (q.Length == 0) return [];
            var rakam = q.Replace(" ", "").Replace("-", "");
            var telefonla = rakam.Length >= 3 && rakam.All(char.IsAsciiDigit);
            using var cmd = c.CreateCommand();
            if (telefonla)
            {
                cmd.CommandText = "SELECT id, ad, telefon FROM musteri WHERE REPLACE(REPLACE(telefon,' ',''),'-','') LIKE @p ORDER BY ad LIMIT 20";
                cmd.Parameters.AddWithValue("@p", "%" + rakam + "%");
            }
            else
            {
                var (kosul, desenler) = KelimeAramasi(q);
                cmd.CommandText = $"SELECT id, ad, telefon FROM musteri WHERE {kosul} ORDER BY ad LIMIT 20";
                DesenleriEkle(cmd, desenler);
            }
            return Ozetler(cmd);
        }
    }

    List<MusteriOzet> Ozetler(SqliteCommand cmd)
    {
        var bulunan = new List<Musteri>();
        using (var r = cmd.ExecuteReader())
            while (r.Read()) bulunan.Add(new(r.GetInt64(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2)));
        return bulunan.Select(x => new MusteriOzet(x.Id, x.Ad, x.Telefon, Borc(x.Id), BorcTarihi(x.Id))).ToList();
    }

    // FIFO: ödemeler en eski kalemden düşer; kapanmamış ilk kalemin tarihi döner.
    string? BorcTarihi(long musteriId)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            SELECT tarih, tutar FROM (
              SELECT MIN(tarih) AS tarih, SUM(adet * birim_kurus) AS tutar FROM hareket
              WHERE tur='satis' AND musteri_id=@m AND iptal_tarih IS NULL GROUP BY COALESCE(fis_id, id)
              UNION ALL
              SELECT tarih, tutar_kurus FROM borc WHERE tur='acilis' AND musteri_id=@m AND iptal_tarih IS NULL)
            ORDER BY tarih;
            SELECT COALESCE(SUM(tutar_kurus), 0) FROM borc WHERE tur='odeme' AND musteri_id=@m AND iptal_tarih IS NULL;
            """;
        cmd.Parameters.AddWithValue("@m", musteriId);
        using var r = cmd.ExecuteReader();
        var kalemler = new List<(string Tarih, long Tutar)>();
        while (r.Read()) kalemler.Add((r.GetString(0), r.GetInt64(1)));
        r.NextResult(); r.Read();
        var kalan = r.GetInt64(0);
        foreach (var (t, tutar) in kalemler)
        {
            if (kalan < tutar) return t;
            kalan -= tutar;
        }
        return null;
    }

    const long AzamiTutar = 1_000_000_000;

    static void TutarDogrula(long tutarKurus)
    {
        if (tutarKurus <= 0) throw new MagazaHatasi("Tutar sıfırdan büyük olmalı");
        if (tutarKurus > AzamiTutar) throw new MagazaHatasi("Tutar çok büyük");
    }

    long BorcEkle(long musteriId, string tur, long tutarKurus, string tarih, string? aciklama)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            INSERT INTO borc (tarih, musteri_id, tur, tutar_kurus, aciklama) VALUES (@t, @m, @tur, @k, @a);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@t", tarih);
        cmd.Parameters.AddWithValue("@m", musteriId);
        cmd.Parameters.AddWithValue("@tur", tur);
        cmd.Parameters.AddWithValue("@k", tutarKurus);
        var a = (aciklama ?? "").Trim();
        cmd.Parameters.AddWithValue("@a", a.Length == 0 ? DBNull.Value : a);
        return (long)cmd.ExecuteScalar()!;
    }

    public long AcilisBorcu(long musteriId, long tutarKurus, string? gun, string? aciklama)
    {
        lock (_kilit)
        {
            TutarDogrula(tutarKurus);
            var bugun = DateTime.Today;
            var g = bugun;
            if (!string.IsNullOrWhiteSpace(gun)
                && !DateTime.TryParseExact(gun.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out g))
                throw new MagazaHatasi("Tarih geçersiz");
            if (g > bugun) throw new MagazaHatasi("İleri tarih girilemez");
            MusteriGetir(musteriId);
            return BorcEkle(musteriId, "acilis", tutarKurus, g.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " 00:00:00", aciklama);
        }
    }

    public long OdemeAl(long musteriId, long tutarKurus)
    {
        lock (_kilit)
        {
            TutarDogrula(tutarKurus);
            MusteriGetir(musteriId);
            var borc = Borc(musteriId);
            if (tutarKurus > borc)
                throw new MagazaHatasi($"Borç {(borc / 100m).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',')} TL, fazla ödeme alınamaz");
            return BorcEkle(musteriId, "odeme", tutarKurus, Simdi(), null);
        }
    }

    public void BorcIptal(long borcId)
    {
        lock (_kilit)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "UPDATE borc SET iptal_tarih=@t WHERE id=@i AND iptal_tarih IS NULL";
            cmd.Parameters.AddWithValue("@t", Simdi());
            cmd.Parameters.AddWithValue("@i", borcId);
            if (cmd.ExecuteNonQuery() == 0) throw new MagazaHatasi("Kayıt bulunamadı");
        }
    }

    public void VeresiyeIptal(long fisId)
    {
        lock (_kilit)
        {
            using var tx = c.BeginTransaction();
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT COUNT(*) FROM hareket WHERE tur='satis' AND COALESCE(fis_id, id)=@k AND musteri_id IS NOT NULL AND iptal_tarih IS NULL";
                cmd.Parameters.AddWithValue("@k", fisId);
                if ((long)cmd.ExecuteScalar()! == 0) throw new MagazaHatasi("Kayıt bulunamadı");
            }
            FisStokIade(tx, fisId);
            Calistir(tx, "UPDATE hareket SET iptal_tarih=@t WHERE tur='satis' AND COALESCE(fis_id, id)=@k", ("@t", Simdi()), ("@k", fisId));
            tx.Commit();
        }
    }

    public List<MusteriOzet> BorcListesi()
    {
        lock (_kilit)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT id, ad, telefon FROM musteri ORDER BY ad";
            // OrderBy kararlı: eşitlerde SQL'in ad sırası kalır.
            return Ozetler(cmd)
                .OrderBy(x => x.BorcKurus <= 0)
                .ThenBy(x => x.BorcKurus > 0 ? x.BorcTarihi : null, StringComparer.Ordinal)
                .ToList();
        }
    }

    public MusteriDetayi MusteriDetay(long id)
    {
        lock (_kilit)
        {
            var m = MusteriGetir(id);
            using var cmd = c.CreateCommand();
            cmd.CommandText = """
                SELECT h.tarih, 'veresiye', NULL, h.fis_id, u.ad, h.adet, h.adet * h.birim_kurus, NULL, 0 AS kaynak, h.id
                FROM hareket h JOIN urun u ON u.id = h.urun_id
                WHERE h.tur='satis' AND h.musteri_id=@m AND h.iptal_tarih IS NULL
                UNION ALL
                SELECT tarih, tur, id, NULL, NULL, NULL, tutar_kurus, aciklama, 1, id
                FROM borc WHERE musteri_id=@m AND iptal_tarih IS NULL
                ORDER BY 1, 9, 10
                """;
            cmd.Parameters.AddWithValue("@m", id);
            var satirlar = new List<DetaySatiri>();
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    satirlar.Add(new(r.GetString(0), r.GetString(1), Lg(r, 2), Lg(r, 3), r.IsDBNull(4) ? null : r.GetString(4),
                        Lg(r, 5), r.GetInt64(6), r.IsDBNull(7) ? null : r.GetString(7)));
            return new(m, Borc(id), BorcTarihi(id), satirlar);
        }
    }
}
