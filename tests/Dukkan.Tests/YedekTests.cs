using Dukkan;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Dukkan.Tests;

public class YedekTests : IDisposable
{
    readonly string klasor = Path.Combine(Path.GetTempPath(), "dukkan-yedek-test-" + Guid.NewGuid().ToString("N"));
    readonly SqliteConnection c = Db.Ac("Data Source=:memory:");

    public YedekTests()
    {
        Db.SemaOlustur(c);
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            INSERT INTO urun (ad, ad_arama, satis_kurus, stok) VALUES ('Kalem', 'kalem', 500, 10);
            INSERT INTO urun (ad, ad_arama, satis_kurus, stok) VALUES ('Silgi', 'silgi', 300, 5);
            """;
        cmd.ExecuteNonQuery();
    }

    public void Dispose()
    {
        c.Dispose();
        if (Directory.Exists(klasor)) Directory.Delete(klasor, true);
    }

    static long UrunSayisi(SqliteConnection b)
    {
        using var cmd = b.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM urun";
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public void Al_gunde_bir_kez_yazar()
    {
        var gun = new DateTime(2026, 12, 2, 9, 0, 0);
        var yol = Yedek.Al(c, klasor, gun);
        Assert.Equal(Path.Combine(klasor, "dukkan-2026-12-02.db"), yol);
        Assert.Null(Yedek.Al(c, klasor, gun.AddHours(5)));
        Assert.Single(Directory.GetFiles(klasor, "dukkan-*.db"));

        using var kopya = new SqliteConnection($"Data Source={yol};Pooling=False");
        kopya.Open();
        Assert.Equal(UrunSayisi(c), UrunSayisi(kopya));
    }

    [Fact]
    public void Al_son_10_kopyayi_tutar()
    {
        var ilk = new DateTime(2026, 11, 1);
        for (var i = 0; i < 12; i++) Yedek.Al(c, klasor, ilk.AddDays(i));

        var adlar = Directory.GetFiles(klasor, "dukkan-*.db").Select(Path.GetFileName).ToList();
        Assert.Equal(10, adlar.Count);
        Assert.DoesNotContain("dukkan-2026-11-01.db", adlar);
        Assert.DoesNotContain("dukkan-2026-11-02.db", adlar);
        Assert.Contains("dukkan-2026-11-12.db", adlar);
    }
}
