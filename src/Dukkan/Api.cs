using System.Reflection;

namespace Dukkan;

public record UrunYeni(string? Barkod, string Ad, long SatisKurus, long? AlisKurus);
public record UrunGuncel(string? Barkod, string Ad, long SatisKurus, long Stok, bool Pasif, long? AlisKurus);
public record FisIstek(List<FisSatiri> Satirlar, long? MusteriId = null);
public record MusteriIstek(string? Ad, string? Telefon);
public record OdemeIstek(long TutarKurus);
public record AcilisIstek(long TutarKurus, string? Gun, string? Aciklama);
public record GirisIstek(long UrunId, long Adet, long? YeniFiyatKurus, long? YeniAlisKurus);

public static class Api
{
    public static void Esle(WebApplication app, Magaza m)
    {
        app.Use(async (ctx, next) =>
        {
            try { await next(); }
            catch (MagazaHatasi e)
            {
                ctx.Response.StatusCode = 400;
                await ctx.Response.WriteAsJsonAsync(new { hata = e.Message });
            }
        });

        app.MapGet("/", () =>
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("index.html")!;
            using var r = new StreamReader(s);
            return Results.Content(r.ReadToEnd(), "text/html; charset=utf-8");
        });
        app.MapGet("/api/ara", (string? q, int? n) => m.AdaGoreAra(q ?? "", Math.Clamp(n ?? 50, 1, 50)));
        app.MapGet("/api/barkod", (string? b) => m.BarkodlaBul(b ?? ""));
        app.MapGet("/api/urun/{id:long}", (long id) => m.Getir(id));
        app.MapPost("/api/urun", (UrunYeni u) => new { id = m.YeniUrun(u.Barkod, u.Ad, u.SatisKurus, u.AlisKurus) });
        app.MapPut("/api/urun/{id:long}", (long id, UrunGuncel u) =>
        {
            m.Duzenle(id, u.Barkod, u.Ad, u.SatisKurus, u.Stok, u.Pasif, u.AlisKurus);
            return Results.NoContent();
        });
        app.MapPost("/api/fis", (FisIstek f) => new { fisId = m.FisKaydet(f.Satirlar, f.MusteriId) });
        app.MapPost("/api/fis/{fisId:long}/yazdir", (long fisId) =>
        {
            var (tarih, kalemler) = m.FisKalemleri(fisId);
            Fis.Yazdir(Fis.FisMetni(tarih, kalemler));
            return Results.NoContent();
        });
        app.MapGet("/api/musteri", (string? q) => m.MusteriAra(q));
        app.MapPost("/api/musteri", (MusteriIstek i) => new { id = m.YeniMusteri(i.Ad, i.Telefon) });
        app.MapPut("/api/musteri/{id:long}", (long id, MusteriIstek i) =>
        {
            m.MusteriDuzenle(id, i.Ad, i.Telefon);
            return Results.NoContent();
        });
        app.MapGet("/api/borclar", () => m.BorcListesi());
        app.MapGet("/api/musteri/{id:long}", (long id) => m.MusteriDetay(id));
        app.MapPost("/api/musteri/{id:long}/odeme", (long id, OdemeIstek i) => new { id = m.OdemeAl(id, i.TutarKurus) });
        app.MapPost("/api/musteri/{id:long}/acilis", (long id, AcilisIstek i) => new { id = m.AcilisBorcu(id, i.TutarKurus, i.Gun, i.Aciklama) });
        app.MapPost("/api/borc-iptal/{id:long}", (long id) =>
        {
            m.BorcIptal(id);
            return Results.NoContent();
        });
        app.MapPost("/api/veresiye-iptal/{fisId:long}", (long fisId) =>
        {
            m.VeresiyeIptal(fisId);
            return Results.NoContent();
        });
        app.MapPost("/api/giris", (GirisIstek g) => new { stok = m.MalGirisi(g.UrunId, g.Adet, g.YeniFiyatKurus, g.YeniAlisKurus) });
        app.MapGet("/api/son", (string? sekme) =>
            m.Son(sekme ?? "") is { } s ? Results.Ok(s) : Results.NoContent());
        app.MapGet("/api/rapor", () => m.SatisRaporu());
        app.MapPost("/api/geri-al/{hareketId:long}", (long hareketId) =>
        {
            m.GeriAl(hareketId);
            return Results.NoContent();
        });
    }
}
