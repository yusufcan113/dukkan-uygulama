using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Logging;

namespace Dukkan;

static class Program
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool AttachConsole(int pid);

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--aktar")
        {
            AttachConsole(-1);
            Environment.Exit(Aktarim.Calistir(args));
            return;
        }

        // İki pencere aynı veritabanına iki sunucu açmasın.
        using var tekKopya = new Mutex(true, @"Local\DukkanUygulamasi", out var ilk);
        if (!ilk) { MessageBox.Show("Dükkan zaten açık.", "Dükkan"); return; }
        try
        {
            var baglanti = Db.Ac($"Data Source={Path.Combine(AppContext.BaseDirectory, "dukkan.db")}");
            Db.SemaOlustur(baglanti);
            // Yedek alınamaması satışı durdurmamalı ama fark edilmeli.
            try { Yedek.Al(baglanti, Path.Combine(AppContext.BaseDirectory, "yedek"), DateTime.Now); }
            catch (Exception e) { MessageBox.Show("Yedek alınamadı: " + e.Message, "Dükkan"); }

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.SetMinimumLevel(LogLevel.Warning);
            var app = builder.Build();
            Api.Esle(app, new Magaza(baglanti));
            app.StartAsync().GetAwaiter().GetResult();
            var adres = app.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>()
                .Features.Get<IServerAddressesFeature>()!.Addresses.First();

            ApplicationConfiguration.Initialize();
            Application.Run(new AnaPencere(adres));
            app.StopAsync().GetAwaiter().GetResult();
        }
        catch (Exception e)   // WinExe: konsol yok, hata sessiz kalmasın
        {
            MessageBox.Show("Dükkan açılamadı: " + e.Message, "Dükkan");
        }
    }
}
