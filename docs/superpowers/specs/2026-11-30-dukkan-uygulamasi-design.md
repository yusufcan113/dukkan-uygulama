# Dükkan Uygulaması — Tasarım

Tarih: 2026-11-30
Durum: Onaylandı (2026-12-01)

## 1. Amaç ve neden

Dükkanda yıllardır kullanılan eski "Akıllı Program" yerine geçecek, sade bir stok + satış uygulaması.

Eski program çok eski, karmaşık ve kullanılmayan modüllerle dolu. Veritabanında ~330 tablo var ve çoğu boş: tarım, hastane, emlak, araç kiralama gibi modüller. Dükkanı kullananlar teknolojiden uzak.

**Başarı ölçütü:** Kimse göstermeden, ilk gün ürün girişi ve satış yapılabilmesi.

## 2. Hedefler, hedef dışı olanlar, anti-hedefler

**Hedefler**
- Barkod okutarak ya da ürün adı yazarak satış yapmak.
- Barkod okutarak ya da ürün adı yazarak mal girişi yapmak.
- Ürün bilgilerini düzeltebilmek: ad, fiyat, stok, barkod, pasif.
- Yanlış yapılan son işlemi geri alabilmek.
- Eski programdaki ürün kartlarını (5467 ürün) kayıpsız aktarmak.
- Her satış, mal girişi ve stok düzeltmesini tarih/saatle kaydetmek. Kayıtlar ileride rapor ve iade için kullanılabilir.

**Hedef dışı (şimdilik yok, ileride olabilir)**
- Sepet (birden fazla ürünü tek fişte satmak)
- İade
- Kâr/ciro raporu
- Fatura
- Yazarkasa bağlantısı
- Çoklu kullanıcı / yetki
- Birden fazla bilgisayar
- Yedekleme. Kullanıcı kararı: gerek yok. Veri tek bilgisayarda, tek dosyada durur.

**Anti-hedef**
- Ekran ve sekme birikmesi, yani eski programı yeniden yapmak. Her özellik için şu sorulur: "Mevcut iki sekmeden birine bir şey ekliyor mu?"
- Tersi de anti-hedef: her şeyi tek bir sayfaya sıkıştırıp o sayfayı karmaşık hale getirmek (kullanıcı kararı).

## 3. Kısıtlar

- **Ortam:** Tek bilgisayar, tek kullanıcı. Windows 11, internet var.
- **Barkod okuyucu:** USB barkod okuyucu klavye gibi davranır. Barkodu yazar, sonunda Enter gönderir.
- **Kurulum:** "Exe'ye bas, çalışsın." Kurulum sihirbazı, ayrı veritabanı sunucusu ya da tarayıcı açma olmayacak.
- **Satış birimi:** Her şey adetle satılır. Kilo/metre yok, stok tam sayıdır. Eski veride ürünlerin %99.8'i ADET; kalan 9 tuhaf birim yok sayılır.
- **KDV ve para birimi:** Eski veride KDV her üründe 0, para birimi her üründe TL. Yeni uygulamada KDV ve para birimi alanı yok.
- **Barkodlar:** Ürünler farklı firmalardan geliyor ve barkodlar tutarsız. Kullanıcı kararı: aktarımda barkodlar değiştirilmez, temizlenmez. Veri olduğu gibi aktarılır. Eski verideki durum:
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
   - Hedef makine Windows 11. WebView2 Runtime Windows 11'de hazır gelir, pakete gömülmesi gerekmez.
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

**Hareket kayıtları.** Stok her zaman bir hareket kaydıyla değişir; stok değeri sessizce üzerine yazılmaz. Üç tür kayıt vardır:
- **Satış:** tarih-saat, ürün, adet, o satışta uygulanan birim fiyat, toplam.
- **Mal girişi:** tarih-saat, ürün, adet, (varsa) yeni satış fiyatı.
- **Stok düzeltme:** tarih-saat, ürün, eski stok, yeni stok. Ürün düzenlemede stok elle değiştirildiğinde oluşur.

Her hareket kaydında bir **iptal** işareti ve iptal tarih-saati bulunur. Kayıtlar silinmez, yalnızca iptal edilir.

Not: Eski verideki bazı stoklar 32-bit tam sayıya sığmaz (bkz. 5.6). Stok alanı 64-bit olmalı.

### 5.2 Ekran

Tek pencere, iki sekme. Sekmeler üstte iki büyük düğme olarak durur.

- **Satış** (açılışta varsayılan): Sadece satış yapılır, başka bir şey yoktur.
- **Ürünler:** Mal girişi, yeni ürün ekleme ve ürün düzenleme burada yapılır.

Her iki sekmede en üstte aynı arama kutusu bulunur ve imleç hep oradadır.

**Satış sekmesi:**
```
┌──────────────────────────────────────────────┐
│  [ SATIŞ ]   [ ÜRÜNLER ]                     │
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
│                                              │
│  Son: ROSE LEĞEN 8NO x1  180,00  [Geri al]   │
└──────────────────────────────────────────────┘
```

**Ürünler sekmesi:**
```
┌──────────────────────────────────────────────┐
│  [ SATIŞ ]   [ ÜRÜNLER ]                     │
│  ┌────────────────────────────────────────┐  │
│  │ Barkod okut veya ürün adı yaz...       │  │
│  └────────────────────────────────────────┘  │
│                                              │
│   ROSE LEĞEN 8NO              Stok: 18       │
│                                              │
│   Gelen adet: [    ]   Yeni fiyat: [180,00]  │
│          [   STOĞA EKLE   ]                  │
│                                              │
│   [ Düzenle ]                                │
│                                              │
│  Son: ROSE LEĞEN 8NO +12           [Geri al] │
└──────────────────────────────────────────────┘
```

### 5.3 Arama (barkod + ad)

- **Enter basılınca:** Girilen metin önce barkodla birebir aranır. Okuyucu her zaman Enter gönderir; elle yazıp Enter'a basmak da aynı yoldan geçer.
  - Tek aktif eşleşme varsa ürün doğrudan açılır.
  - Birden fazla eşleşme varsa liste gösterilir, kullanıcı seçer.
  - Barkod eşleşmesi yoksa ada göre arama sonuçları gösterilir.
- **Yazarken:** Ada göre canlı arama yapılır ve eşleşen ürünler liste halinde gösterilir. Okla veya tıklayarak seçilir.
- **Büyük/küçük harf ve Türkçe karakterler:** Ad araması bunlara duyarsız olmalı (İ/i, I/ı, Ş/ş vb.). Eski veride adlar büyük harf ve Türkçe karakterli. SQLite'ın kendi `LIKE`'ı Türkçe harfleri doğru eşlemez; bu yüzden aramaya özel, normalize edilmiş bir ad sütunu gerekir.
- **Pasif ürünler** ad aramasında çıkmaz. Barkodla birebir eşleşen tek ürün pasifse:
  - Satış sekmesinde "Bu ürün pasif" uyarısı çıkar ve satış yapılmaz.
  - Ürünler sekmesinde "Bu ürün pasif, aktifleştirilsin mi?" diye sorulur. Böylece aynı barkodla ikinci bir ürün oluşmaz.

### 5.4 Satış sekmesi akışı

1. Ürün bulunur (5.3). Ad ve fiyat büyük gösterilir. Adet varsayılan 1'dir.
2. Fiyat değiştirilebilir. Değişiklik **sadece o satışa uygulanır**; ürünün kayıtlı fiyatı değişmez.
3. "Satış yap" ile satış kaydedilir ve stoktan düşülür.
4. Stok 0 veya altındaysa satış engellenmez; uyarı verilir ve stok eksiye düşebilir.
5. Kayıtsız ürün satılamaz. Arama sonuç vermezse "Ürün bulunamadı" uyarısı çıkar. Bu sekmede yeni ürün eklenemez.
6. Satıştan sonra ekran temizlenir ve imleç arama kutusuna döner.

### 5.5 Ürünler sekmesi akışları

**Mal girişi**
1. Ürün bulunursa gelen adet girilir ve stoğa eklenir. İstenirse satış fiyatı da güncellenir.
2. Okutulan barkod kayıtlı değilse yeni ürün için ad ve satış fiyatı sorulur, sonra adet girilir.
3. Barkodsuz yeni ürün de eklenebilir. Ad yazılıp bulunamadığında "Yeni ürün olarak ekle" seçeneği çıkar.

**Ürün düzenleme** ("Düzenle" düğmesi)
- Ad, satış fiyatı, stok, barkod ve pasif değiştirilebilir.
- Stok elle değiştirilirse bir stok düzeltme kaydı oluşur (5.1).
- Barkod alanına okuyucuyla okutulabilir. Böylece yazılı barkodlu veya barkodsuz eski ürünlere gerçek barkodları eklenebilir.
- Okutulan barkod başka bir üründe zaten varsa uyarı verilir ama engellenmez (barkodlar tekil değil).

### 5.6 Son işlemi geri alma

POS uygulamalarındaki yaygın "iptal (void)" mantığı kullanılır: kayıt silinmez, iptal olarak işaretlenir.

- Her sekmenin altında o sekmede yapılan son işlem gösterilir ve yanında "Geri al" düğmesi durur.
  - Satış sekmesinde son satış.
  - Ürünler sekmesinde son mal girişi veya son stok düzeltmesi.
- "Geri al" önce onay sorar. Onaylanırsa kayıt iptal işaretlenir ve stok eski haline döner.
- Sadece en son işlem geri alınabilir. Daha eski hatalar ürün düzenlemeden stok düzeltilerek çözülür.
- Mal girişiyle yapılan fiyat değişikliği geri alınırsa fiyat da eski değerine döner.

### 5.7 Eski veriden aktarım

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
- **Aktarım sonunda rapor:** Kullanıcının ürün düzenlemeden elle düzeltmesi için şu listeler gösterilir:
  - mutlak değeri çok büyük stoklar
  - fiyatı 0 olan 9 ürün
  - tekrar eden barkodlar
- **Tek seferlik iş:** Aktarım uygulamanın parçası değildir. Geliştirme bilgisayarında (LocalDB + sqlcmd var) çalıştırılır ve sonuçta hazır SQLite dosyası üretilir.
- **Tekrar çalıştırılabilir olmalı.** Dükkan, yeni uygulama yapılırken eski programla satmaya devam ediyor ve stoklar değişecek. Geçiş günü güncel `.mdf` ile aktarım baştan çalıştırılır. Hedef veritabanı her seferinde boş başlar; o güne kadar yapılan deneme satışları ve girişleri silinir.

## 6. Uygulayıcıya bırakılanlar

- Proje yapısı, kütüphaneler, SQLite erişim yöntemi (EF Core veya Dapper)
- .NET sürümü. Öneri: güncel LTS sürümü (.NET 10).
- Para tutarlarının saklanma şekli (kuruş olarak tam sayı veya decimal)
- Türkçe ad normalizasyonunun nasıl yapılacağı
- Tek exe paketleme şekli (self-contained, single-file publish)
- Aktarım biçimi: ayrı bir uygulama değil. Bir betik eski veriyi sqlcmd ile TSV'ye aktarır; uygulamanın `--aktar` modu bu dosyayı SQLite'a yükler. Böylece arama için ad normalizasyonu uygulamayla aynı kodu kullanır. Uygulayıcının kararı.
- Görsel stil. Sınırlar: büyük yazı, az öğe, sade.

## 7. Notlar

- Proje git ile takip ediliyor: https://github.com/yusufcan113/dukkan-uygulama
- `eski-veri\` klasörü (~180 MB, ticari veri içerir) `.gitignore` ile depo dışında tutuluyor.
- SQLite veritabanı dosyası da depoya girmez.
