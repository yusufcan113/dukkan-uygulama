# Dükkan

Stok ve satış programı. Tek dosya: `Dukkan.exe`. Veriler exe'nin yanındaki `dukkan.db` dosyasında durur.

## Önemli: `dukkan.db`

- `dukkan.db` tüm satışların asıl kaydıdır.
- Program açılışta ve açık kaldığı sürece saatte bir, o gün henüz alınmadıysa, exe'nin yanındaki `yedek\` klasörüne bir kopya alır (`dukkan-yyyy-MM-dd.db`, günde 1 kopya). Son 10 kopya kalır, daha eskiler silinir.
- Yedek alınamazsa program "Yedek alınamadı" der ama açılmaya devam eder.
- **Yedekten geri yükleme:** Programı kapatın. Mevcut `dukkan.db` dosyasını ayrı bir yere kopyalayın (silmeyin). İstediğiniz yedek kopyayı `yedek\` klasöründen alıp exe'nin yanına `dukkan.db` adıyla koyun. Programı açın.
- Exe'nin bulunduğu klasörü **asla silmeyin, boşaltmayın**.
- Exe'nin klasörü yazılabilir olmalı (ör. `C:\Dukkan`). `Program Files` altına **koymayın**: program `dukkan.db` dosyasını ve `Dukkan.exe.WebView2\` klasörünü oraya yazar.
- Program aynı anda iki kez açılmaz ("Dükkan zaten açık.").

## Fiş yazıcısı

Satış bitince çıkan FİŞ YAZDIR düğmesi bilgi fişini Windows'un varsayılan yazıcısına basar.

1. Rongta sürücüsünü kurun.
2. Windows Ayarlar > Yazıcılar bölümünden Rongta'yı **varsayılan yazıcı** yapın.
3. Sürücü ayarlarında kâğıdı 80 mm, kesmeyi "belge sonunda" seçin.
4. Kâğıt boyutu yanlışsa fiş kısa ya da kesik çıkar.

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
3. Dükkan bilgisayarında programı kapatın. Exe'nin yanındaki deneme `dukkan.db` dosyasını ve varsa `dukkan.db-journal` dosyasını silin. Bu adım deneme satışlarını **ve o dosyaya girilmiş müşteri/borç kayıtlarını** kasıtlı olarak siler. Defterdeki açılış borçlarını bu yüzden geçiş gününden **sonra** girin.
4. Geliştirme bilgisayarında aktarımı çalıştırın (yukarıdaki komut).
5. Oluşan `dukkan.db` dosyasını dükkan bilgisayarında `Dukkan.exe`'nin yanına kopyalayın.
6. Programı açın. Rapordaki ürünleri Ürünler sekmesinde bulup **Düzenle** ile düzeltin.

## Güncelleme adımları

1. Programı kapatın.
2. Canlı klasörde bugünün tarihiyle `eski-surum\yyyy-MM-dd\` klasörünü açın (ör. `eski-surum\2026-12-02\`).
3. Çalışan `Dukkan.exe` ve `dukkan.db` dosyalarını bu klasöre **kopyalayın** (taşımayın).
4. Yeni `yayin\Dukkan.exe` dosyasını canlı klasördeki `Dukkan.exe`'nin **üzerine kopyalayın**. Sadece bu dosyayı değiştirin; klasörü silmeyin, `dukkan.db`'ye dokunmayın.
5. Programı açın, bir ürün arayıp satış ekranına bakın.
6. Sorun çıkarsa: programı kapatın, `eski-surum\yyyy-MM-dd\` içindeki **yalnız `Dukkan.exe`**'yi geri koyun, programı açın.
   `dukkan.db`'yi geri koymayın: yeni sürümle o arada yapılan satışlar ve borç kayıtları silinir. `dukkan.db`'yi yalnız program hiç açılmıyorsa geri koyun; önce mevcut `dukkan.db`'yi ayrı bir yere kopyalayın.
   Eski sürümde veresiye satışlar normal satış gibi görünür ve BORÇ sekmesi yoktur. Borç kayıtları silinmez, yeni sürüme dönünce yine görünür.
