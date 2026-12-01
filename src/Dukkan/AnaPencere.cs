using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Dukkan;

public class AnaPencere : Form
{
    public AnaPencere(string adres)
    {
        Text = "Dükkan";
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
