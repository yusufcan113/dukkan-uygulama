using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Dukkan;

public class AnaPencere : Form
{
    public AnaPencere(string adres)
    {
        Text = "Dükkan";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);   // exe ikonu (dukkan.ico) pencerede ve görev çubuğunda
        Size = new Size(1100, 750);   // "geri yükle"de varsayılan 300x300'e düşmesin
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        var wv = new WebView2 { Dock = DockStyle.Fill };
        Controls.Add(wv);
        Load += async (_, _) =>
        {
            try
            {
                await wv.EnsureCoreWebView2Async();
                // Tarayıcı gibi değil uygulama gibi davransın: F5/Ctrl+P/yakınlaştırma/durum çubuğu yok.
                var ayar = wv.CoreWebView2.Settings;
                ayar.AreBrowserAcceleratorKeysEnabled = false;
                ayar.IsZoomControlEnabled = false;
                ayar.IsPinchZoomEnabled = false;
                ayar.IsStatusBarEnabled = false;
#if !DEBUG
                ayar.AreDevToolsEnabled = false;
#endif
                // Sağ tık menüsü yalnız yazı kutularında kalsın (kes/kopyala/yapıştır).
                wv.CoreWebView2.ContextMenuRequested += (_, e) => { if (!e.ContextMenuTarget.IsEditable) e.Handled = true; };
                wv.Source = new Uri(adres);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                MessageBox.Show("WebView2 bulunamadı", "Dükkan");
                Close();
            }
            catch (Exception e)   // async void: yakalanmayan hata uygulamayı sessizce düşürür
            {
                MessageBox.Show("Pencere açılamadı: " + e.Message, "Dükkan");
                Close();
            }
        };
    }
}
