# Dükkan

Stok ve satış programı. Tek dosya: `Dukkan.exe`. Veriler exe'nin yanındaki `dukkan.db` dosyasında durur.

## Önemli: `dukkan.db`

- `dukkan.db` her satışın **tek kopyasıdır**. Yedek yoktur.
- Exe'nin bulunduğu klasörü **asla silmeyin, boşaltmayın**.
- Exe'nin klasörü yazılabilir olmalı (ör. `C:\Dukkan`). `Program Files` altına **koymayın**: program `dukkan.db` dosyasını ve `Dukkan.exe.WebView2\` klasörünü oraya yazar.
- Program aynı anda iki kez açılmaz ("Dükkan zaten açık.").

## Derleme (geliştirme bilgisayarı)

```powershell
.\yayinla.ps1
```

Çıktı: `yayin\Dukkan.exe`. `yayinla.ps1` `yayin\` klasörünü temizlemez. Bu yüzden dükkandaki canlı klasörü asla yayın çıktısı olarak kullanmayın.

## Eski programdan ürün aktarımı

Aktarım **geliştirme bilgisayarında** çalışır (LocalDB ve `sqlcmd` orada kurulu):

```powershell
.\aktarim\aktar.ps1 -Hedef C:\gecici\dukkan.db
```

- Eski `.mdf`/`.ldf` dosyaları `eski-veri\` altında olmalı. Betik orijinallere dokunmaz, kopyası üzerinde çalışır.
- Hedef dosya zaten varsa aktarım durur. Önce eskisini silin.
- Sonunda bir rapor yazar (saçma stok, fiyatı 0 olan, tekrar eden barkod).
- Oluşan `dukkan.db` dosyasını dükkan bilgisayarında `Dukkan.exe`'nin yanına kopyalayın.

## Geçiş günü

1. Eski programı kapatın.
2. Güncel `.mdf` ve `.ldf` dosyalarını geliştirme bilgisayarındaki `eski-veri\` klasörüne kopyalayın. Dosya kullanımda derse eski SQL Server hizmetini durdurun (Hizmetler > SQL Server), kopyalayın, sonra yeniden başlatın.
3. Dükkan bilgisayarında programı kapatın. Exe'nin yanındaki deneme `dukkan.db` dosyasını ve varsa `dukkan.db-journal` dosyasını silin. Bu adım deneme satışlarını kasıtlı olarak siler.
4. Geliştirme bilgisayarında aktarımı çalıştırın (yukarıdaki komut).
5. Oluşan `dukkan.db` dosyasını dükkan bilgisayarında `Dukkan.exe`'nin yanına kopyalayın.
6. Programı açın. Rapordaki ürünleri Ürünler sekmesinde bulup **Düzenle** ile düzeltin.

## Güncelleme

1. Programı kapatın.
2. Yeni `yayin\Dukkan.exe` dosyasını canlı klasördeki `Dukkan.exe`'nin **üzerine kopyalayın**. Sadece bu dosyayı değiştirin.
3. Klasörü silmeyin, `dukkan.db` dosyasına dokunmayın.
