using System.Reflection;

namespace Dukkan;

public record UrunYeni(string? Barkod, string Ad, long SatisKurus);
public record UrunGuncel(string? Barkod, string Ad, long SatisKurus, long Stok, bool Pasif);
public record SatisIstek(long UrunId, long Adet, long BirimKurus);
public record GirisIstek(long UrunId, long Adet, long? YeniFiyatKurus);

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
        app.MapGet("/api/ara", (string? q) => m.AdaGoreAra(q ?? "", 50));
        app.MapGet("/api/barkod", (string? b) => m.BarkodlaBul(b ?? ""));
        app.MapGet("/api/urun/{id:long}", (long id) => m.Getir(id));
        app.MapPost("/api/urun", (UrunYeni u) => new { id = m.YeniUrun(u.Barkod, u.Ad, u.SatisKurus) });
        app.MapPut("/api/urun/{id:long}", (long id, UrunGuncel u) =>
        {
            m.Duzenle(id, u.Barkod, u.Ad, u.SatisKurus, u.Stok, u.Pasif);
            return Results.NoContent();
        });
        app.MapPost("/api/satis", (SatisIstek s) => new { stok = m.SatisYap(s.UrunId, s.Adet, s.BirimKurus) });
        app.MapPost("/api/giris", (GirisIstek g) => new { stok = m.MalGirisi(g.UrunId, g.Adet, g.YeniFiyatKurus) });
        app.MapGet("/api/son", (string? sekme) =>
            m.Son(sekme ?? "") is { } s ? Results.Ok(s) : Results.NoContent());
        app.MapPost("/api/geri-al/{hareketId:long}", (long hareketId) =>
        {
            m.GeriAl(hareketId);
            return Results.NoContent();
        });
    }
}
