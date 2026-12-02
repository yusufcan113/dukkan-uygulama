# Bilgi fişi (Rongta 80 mm) — kısa tasarım

## Ne için
Bazı müşteriler ne aldığını ve kaç TL tuttuğunu görmek istiyor. Dükkana Rongta RP336 (80 mm, kesicili, USB) alındı. Satıştan sonra istenirse küçük bir bilgi fişi basılır.

## Kabul ölçütü (kullanıcı onayladı, 2026-12-02)
Satışı bitirdikten sonra FİŞ YAZDIR'a basınca Rongta'dan dükkan adı, tarih, ürünler (adet × fiyat), toplam ve "Bilgi fişidir, mali değeri yoktur" yazan, Türkçe harfleri doğru bir fiş çıkar. Yazıcı yoksa ekranda hata görünür, satış etkilenmez.

## Kullanıcının kararları
- **Ne zaman:** Satış (normal ya da veresiye) bittikten sonra ekranda **FİŞ YAZDIR** düğmesi çıkar ve son satışın fişini basar. Düğme bir sonraki satışa kadar durur. Otomatik basma yok.
- **Yazıcı:** Rongta RP336.
- **Dükkan adı (fiş başlığı):** Utku Züccaciye
- Tasarım 2026-12-02 onaylandı.

## Yaklaşımlar
1. **Seçilen: C# tarafında Windows sürücüsüyle basmak (`System.Drawing.Printing.PrintDocument`).** Fişin içeriği fiş numarasıyla veritabanından okunur. Türkçe harfleri sürücü halleder, kesmeyi de sürücü yapar. Proje zaten WinForms kullandığı için yeni bir paket gerekmez.
2. WebView2 `PrintAsync` ile HTML fiş basmak: 80 mm için CSS ve sayfa ayarı uğraştırır, ayrıca gizli bir sayfa gerekir. Kazancı yok.
3. Yazıcıya ham ESC/POS göndermek: winspool P/Invoke ve Türkçe kod sayfası ayarı gerekir. Sürücü varken gereksiz.

## Tasarım
- **Yazıcı:** Windows'un **varsayılan yazıcısı** kullanılır. Kurulumda Rongta varsayılan yapılır (README'ye bir adım eklenir). Yazıcı ayarı ekranı yok.
- **Veri:** `Magaza.FisBilgisi(fisId)`, fişin iptal edilmemiş satırlarını döner: ürün adı, adet, birim fiyat ve tarih. (Kullanıcı kararı: veresiye müşteri adı fişe yazılmaz.) Fiş yoksa ya da bütün satırları iptal edildiyse `MagazaHatasi` verir.
- **Biçim:** Saf bir işlev, fişi sabit genişlikte metin satırlarına çevirir (`FisMetni`, birim testli). Her ürün için önce ad satırı, sonra sağa yaslı `2 x 12,50   25,00`. Altta TOPLAM satırı, en altta "Bilgi fişidir, mali değeri yoktur". Tutar biçimi mevcut `Metin` yardımcılarıyla aynı olur.
- **Basma:** `POST /api/fis/{id}/yazdir` isteği satırları `PrintDocument` ile sabit genişlikli bir yazı tipinde (Consolas) basar. `StandardPrintController` kullanılır, ekrana "Yazdırılıyor" penceresi çıkmaz. Yazıcı yoksa hata 400 döner ve ekrandaki mevcut hata yerinde görünür.
- **Ekran:** `satisBitir` dönen fiş numarasını saklar, FİŞ YAZDIR düğmesi görünür. Yeni bir sepete ürün eklenince düğme kaybolur.

## Kapsam dışı
Geçmiş satışların fişini yeniden basmak, yazıcı seçme ekranı, logo, borç bakiyesini fişe yazmak, mali fiş.

## Yapan kişiye bırakılanlar
Yazı tipi boyutu ve satır genişliği (80 mm rulo, yaklaşık 42 karakter) gerçek yazıcıda denenerek ayarlanır.
