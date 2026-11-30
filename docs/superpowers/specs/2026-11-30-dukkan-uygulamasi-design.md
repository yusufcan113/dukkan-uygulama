# Dükkan Uygulaması — Tasarım

Tarih: 2026-11-30
Durum: Taslak (onay bekliyor)

## 1. Amaç ve neden

Dükkanda yıllardır kullanılan eski "Akıllı Program" yerine geçecek, sade bir stok + satış uygulaması.

Eski program çok eski, karmaşık ve kullanılmayan modüllerle dolu. Veritabanında ~330 tablo var ve çoğu boş: tarım, hastane, emlak, araç kiralama gibi modüller. Dükkanı kullananlar teknolojiden uzak.

**Başarı ölçütü:** Kimse göstermeden, ilk gün ürün girişi ve satış yapılabilmesi.

## 2. Hedefler, hedef dışı olanlar, anti-hedefler

**Hedefler**
- Barkod okutarak ya da ürün adı yazarak satış yapmak.
- Barkod okutarak ya da ürün adı yazarak mal girişi yapmak.
- Eski programdaki ürün kartlarını (5467 ürün) kayıpsız aktarmak.
- Her satış ve mal girişini tarih/saatle kaydetmek. Kayıtlar ileride rapor ve iade için kullanılabilir.

**Hedef dışı (şimdilik yok, ileride olabilir)**
- Sepet (birden fazla ürünü tek fişte satmak)
- İade
- Kâr/ciro raporu
- Fatura
- Yazarkasa bağlantısı
- Çoklu kullanıcı / yetki
- Birden fazla bilgisayar

**Anti-hedef**
- Ekran ve sekme birikmesi, yani eski programı yeniden yapmak. Her özellik için şu sorulur: "Tek ana ekrana bir şey ekliyor mu?"

## 3. Kısıtlar

- **Ortam:** Tek bilgisayar, tek kullanıcı, Windows.
- **Barkod okuyucu:** USB barkod okuyucu klavye gibi davranır. Barkodu yazar, sonunda Enter gönderir.
- **Kurulum:** "Exe'ye bas, çalışsın." Kurulum sihirbazı, ayrı veritabanı sunucusu ya da tarayıcı açma olmayacak.
- **Satış birimi:** Her şey adetle satılır. Kilo/metre yok, stok tam sayıdır. Eski veride ürünlerin %99.8'i ADET; kalan 9 tuhaf birim yok sayılır.
- **KDV ve para birimi:** Eski veride KDV her üründe 0, para birimi her üründe TL. Yeni uygulamada KDV ve para birimi alanı yok.
- **Barkodlar:** Ürünler farklı firmalardan geliyor ve barkodlar tutarsız. Kullanıcı kararı: barkodlar değiştirilmez, temizlenmez. Veri olduğu gibi aktarılır. Eski verideki durum:
  - 245 ürünün barkodu yok.
  - 561 ürünün barkodunda harf var. 383'ünde barkod alanında ürünün adı yazıyor; diğerleri `AKFIX705`, `KT` gibi kısa kodlar.
  - Bir barkod (`8699120035539`) iki üründe var; biri pasif.
  - Bu yüzden barkod alanı boş olabilir ve tekil (unique) değildir.

## 4. Değerlendirilen yaklaşımlar

1. **ASP.NET Core + SQLite, WebView2 penceresi, tek .exe — SEÇİLDİ.**
   - Uygulama kendi içinde küçük bir web sunucusu çalıştırır ve arayüzü kendi penceresinde (WebView2) gösterir.
   - Pencere kapanınca sunucu da kapanır.
   - SQLite tek bir dosyadır, ayrı sunucu gerektirmez.
   - Seçilme sebebi: Kullanıcı C#/.NET öğreniyor. Arayüz HTML/CSS ile kolayca büyük ve sade yapılabilir. Tek exe şartını karşılar.
2. **WinForms/WPF masaüstü uygulaması.**
   - Tek exe olur, ama büyük ve sade bir arayüz yapmak daha zahmetli.
   - Web bilgisi başka yerde işe yaramaz.
3. **Tarayıcıda açılan yerel web uygulaması.**
   - Kullanıcının tarayıcı açıp adres yazması ya da kısayol kullanması gerekir.
   - Sekme kapanınca sunucu açık kalır. "Exe'ye bas, çalışsın" şartına uymaz.

## 5. Kararlaştırılan tasarım

### 5.1 Veri

**Ürün**
- barkod (metin, boş olabilir, tekil değil)
- ad
- satış fiyatı (TL, kuruşlu)
- alış fiyatı (TL, kuruşlu, eski veriden gelir; şimdilik sadece saklanır)
- stok (tam sayı, eksi olabilir)
- pasif (evet/hayır)
- eski ürün kodu (eski `mlz_kodu`, iz sürmek için)

**Satış kaydı**
- tarih-saat
- ürün
- adet
- o satışta uygulanan birim fiyat
- toplam

**Mal girişi kaydı**
- tarih-saat
- ürün
- adet
- (varsa) yeni satış fiyatı

Not: Eski verideki bazı stoklar 32-bit tam sayıya sığmaz (bkz. 5.5). Stok alanı 64-bit olmalı.

### 5.2 Ekran

Tek pencere, iki mod: **Satış** (açılışta varsayılan) ve **Mal Girişi**. Üstte iki büyük düğme ile geçilir. Her iki modda en üstte aynı arama kutusu bulunur ve imleç hep oradadır.

```
┌──────────────────────────────────────────────┐
│  [ SATIŞ ]   [ MAL GİRİŞİ ]                  │
│  ┌────────────────────────────────────────┐  │
│  │ Barkod okut veya ürün adı yaz...       │  │
│  └────────────────────────────────────────┘  │
│                                              │
│   ROSE LEĞEN 8NO                             │
│   180,00 TL          Stok: 18                │
│                                              │
│   Adet: [ 1 ]    Fiyat: [ 180,00 ]           │
│                                              │
│          [   SATIŞ YAP   ]                   │
└──────────────────────────────────────────────┘
```

### 5.3 Arama (barkod + ad)

- **Enter basılınca:** Girilen metin önce barkodla birebir aranır. Okuyucu her zaman Enter gönderir; elle yazıp Enter'a basmak da aynı yoldan geçer.
  - Tek aktif eşleşme varsa ürün doğrudan açılır.
  - Birden fazla eşleşme varsa liste gösterilir, kullanıcı seçer.
  - Barkod eşleşmesi yoksa ada göre arama sonuçları gösterilir.
- **Yazarken:** Ada göre canlı arama yapılır ve eşleşen ürünler liste halinde gösterilir. Okla veya tıklayarak seçilir.
- **Büyük/küçük harf ve Türkçe karakterler:** Ad araması bunlara duyarsız olmalı (İ/i, I/ı, Ş/ş vb.). Eski veride adlar büyük harf ve Türkçe karakterli. SQLite'ın kendi `LIKE`'ı Türkçe harfleri doğru eşlemez; bu yüzden aramaya özel, normalize edilmiş bir ad sütunu gerekir.
- **Pasif ürünler** aramada çıkmaz.

### 5.4 Akışlar

**Satış**
1. Ürün bulunur (5.3). Ad ve fiyat büyük gösterilir. Adet varsayılan 1'dir.
2. Fiyat değiştirilebilir. Değişiklik **sadece o satışa uygulanır**; ürünün kayıtlı fiyatı değişmez.
3. "Satış yap" ile satış kaydedilir ve stoktan düşülür.
4. Stok 0 veya altındaysa satış engellenmez; uyarı verilir ve stok eksiye düşebilir.
5. Kayıtsız ürün satılamaz. Arama sonuç vermezse "Ürün bulunamadı" uyarısı çıkar.
6. Satıştan sonra ekran temizlenir ve imleç arama kutusuna döner.

**Mal girişi**
1. Ürün bulunursa adet girilir ve stoğa eklenir. İstenirse satış fiyatı da güncellenir.
2. Okutulan barkod kayıtlı değilse yeni ürün için ad ve satış fiyatı sorulur, sonra adet girilir.
3. Barkodsuz yeni ürün de eklenebilmeli. Ad yazılıp bulunamadığında "Yeni ürün olarak ekle" seçeneği çıkar.

### 5.5 Eski veriden aktarım

- **Kaynak:** `eski-veri\AKILLI_PROGRAM.mdf` (SQL Server 2022 formatı), tablo `tbl_mlz_stok`.
- **Orijinal dosyaya asla dokunulmaz.** Attach işlemi dosyanın sürümünü kalıcı olarak yükseltir; bu yüzden her zaman kopyası kullanılır.
- **Alan eşlemesi:**
  - `barkod` → barkod (olduğu gibi; boşsa boş)
  - `mlz_tanim` → ad
  - `satis_fiyat1` → satış fiyatı
  - `alis_fiyat` → alış fiyatı
  - `mevcut_stok` → stok
  - `pasif_kodu` ≠ 0 → pasif
  - `mlz_kodu` → eski ürün kodu
- **Aktarılmayanlar:** Eski satış/alış geçmişi (`tbl_islemler_detay`, 2023-06 → 2026-11), cari hesaplar ve diğer tüm tablolar. Eski `.mdf` arşiv olarak saklanır.
- **Stoklar olduğu gibi gelir:** 673 eksi stok ve absürt değerli 8 ürün dahil. Absürt değerler ±8.69e12 gibi; adet alanına barkod okutulmuş.
- **Aktarım sonunda rapor:** Kullanıcının elle düzeltmesi için şu listeler gösterilir:
  - mutlak değeri çok büyük stoklar
  - fiyatı 0 olan 9 ürün
  - tekrar eden barkodlar
- **Tek seferlik iş:** Aktarım uygulamanın parçası değildir, bir kere çalıştırılır. Geliştirme bilgisayarında (LocalDB + sqlcmd var) yapılır ve sonuçta hazır SQLite dosyası üretilir.

## 6. Uygulayıcıya bırakılanlar

- Proje yapısı, kütüphaneler, SQLite erişim yöntemi (EF Core veya Dapper)
- Para tutarlarının saklanma şekli (kuruş olarak tam sayı veya decimal)
- Türkçe ad normalizasyonunun nasıl yapılacağı
- Tek exe paketleme şekli (self-contained, single-file publish) ve WebView2 Runtime kontrolü
- Aktarım aracının biçimi (konsol uygulaması, script vb.)
- Görsel stil. Sınırlar: büyük yazı, az öğe, sade.

## 7. Notlar

- Proje git ile takip edilecek. `eski-veri\` klasörü (~180 MB, müşteri/ticari veri içerir) depoya eklenmemeli; `.gitignore`'a yazılmalı.
