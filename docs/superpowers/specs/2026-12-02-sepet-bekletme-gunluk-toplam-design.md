# Sepet, müşteri bekletme ve günlük satış toplamı — kısa tasarım

Tarih: 2026-12-02. Ana tasarımın (`2026-11-30-dukkan-uygulamasi-design.md`) ekidir; orada "kapsam dışı" denen **sepet** artık kapsamda.

## Neden

- **Bekletme:** Müşteri birkaç ürün alırken "bir dakika" deyip rafa dönüyor, o sırada başka müşteri geliyor. Kasada ikinci müşteriye geçebilmek, ilki dönünce kaldığı yerden devam etmek gerekiyor. Bugün satış tek ürünlük olduğu için bekletilecek bir şey yok; önce sepet lazım.
- **Günlük toplam:** Akşam dükkandan çıkarken o gün kaç TL satıldığını görmek ve bunu gün gün / ay ay izleyebilmek. Fiş listesi istenmiyor.

## Hedefler

1. Satış bir liste (sepet) olur; "SATIŞI BİTİR" tümünü tek seferde kaydeder.
2. Birden çok satış aynı anda açık durabilir; ekranın altında sekmeler halinde, aralarında tıklayarak geçilir.
3. Satış sekmesinde bugünün toplamı hep görünür; tıklayınca ay ay ve gün gün toplamlar açılır.

## Hedef olmayanlar

- Bekleyen satışların program kapanınca / elektrik gidince / pencere yenilenince korunması (kullanıcı kararı: **silinsin**).
- Fiş listesi, fiş yazdırma, nakit/kart ayrımı, kâr hesabı, ürün bazında rapor.
- Eski programdan satış geçmişi aktarımı (toplamlar geçiş gününden itibaren dolar).
- Yeni sekme. Uygulama iki sekmeli kalır (Satış / Ürünler). Ürünler sekmesine dokunulmaz.

## Anti-hedef

Okutmanın yanlış müşterinin listesine gitmesi. Açık olan satış her an büyük ve belirgin görünmeli.

## Yaklaşımlar

- **A — Sepetler sayfada (seçilen).** Açık/bekleyen listeler sadece `index.html`'deki JS değişkenlerinde. Bitirince tek istekle sunucuya gider, sunucu tek transaction'da yazar. "Kapanınca silinsin" kararına doğrudan uyar, en az kod.
- **B — Her okutma anında veritabanına.** Stok okutunca düşer; vazgeçmede geri ekleme ve kapanışta temizlik gerekir. Karara ters, daha çok iş. Elendi.
- **C — Sepetler sunucu belleğinde.** A'ya göre faydası yok, fazladan uç ve durum. Elendi.

## Tasarım (A)

### Satış ekranı (davranış — kullanıcı onaylı)

- Okutulan/seçilen ürün **açık satışın** listesine satır olarak eklenir. Aynı ürün tekrar okutulursa o satırın adedi 1 artar.
- Satırda adet ve birim fiyat değiştirilebilir; fiyat değişikliği yalnız o satışa uygulanır (mevcut kural). Satır silinebilir.
- Listenin altında toplam tutar ve büyük **SATIŞI BİTİR** düğmesi. Bitince liste kaydedilir, stok o an düşer, açık satış boşalır.
- **Satışı iptal**: listeyi siler, veritabanına bir şey yazılmaz.
- Mevcut uyarılar sürer: kayıtsız barkod satılmaz; pasif ürün listeye eklenmez; stok 0 veya altındaysa uyarı verilir ama eklenir.
- Ekranın altında sekme çubuğu: her açık satış için "Müşteri N · k ürün · X TL", sonunda **+ Yeni satış**. Tıklanan sekme açık satış olur ve büyük/renkli gösterilir. Okutma her zaman açık satışa gider.
- Program açılınca tek boş satış vardır.
- **Son işlemi geri al** (Satış sekmesi): son bitmiş satışı (fişi) bütün satırlarıyla geri alır.

Taslak:

```
[ SATIŞ ]  [ ÜRÜNLER ]                          Bugün: 1.245,00 TL
[ Barkod okut veya ürün adı yaz...                              ]
 Ürün                         Adet   Fiyat     Tutar
 ROSE LEGEN 8NO               [ 2]  [180,00]   360,00   [x]
 DURACELL İNCE ALEM PİL       [ 1]  [ 75,00]    75,00   [x]
                                        TOPLAM 435,00 TL
 [ SATIŞI İPTAL ]                      [   SATIŞI BİTİR   ]
 Son işlem: ...  [Geri al]
───────────────────────────────────────────────────────────────
 [■ Müşteri 2 · 2 ürün · 435 TL]  [Müşteri 1 · 3 ürün · 245 TL]  [+ Yeni satış]
```

### Günlük toplam

- Satış sekmesinin sağ üstünde "Bugün: X TL"; her bitirme ve geri almadan sonra yenilenir.
- Tıklayınca küçük bir pencere: aylar alt alta (en yeni üstte) ve her ayın toplamı; aya tıklayınca o ayın günleri ve gün toplamları açılır.
- Toplam = iptal edilmemiş satış satırlarının `adet × birim_kurus` toplamı, satışın yerel tarihine göre gruplanır.

### Veri ve sunucu

- `hareket` tablosuna `fis_id INTEGER NULL` sütunu. Açılışta sütun yoksa `ALTER TABLE` ile eklenir (mevcut `dukkan.db` dosyaları bozulmadan). Eski satış satırlarında `fis_id` boş kalır; her biri tek satırlık fiş sayılır.
- Yeni uç: bir fişin satırlarını (`urunId`, `adet`, `birimKurus`) alır, hepsini tek transaction'da yazar; satırlardan biri geçersizse (pasif ürün, adet/fiyat sınırı, boş liste) hiçbiri yazılmaz ve hata mesajı döner. Doğrulamalar bugünkü `SatisYap` ile aynı.
- Satış sekmesinin "son işlem"i ve geri alma fiş düzeyinde çalışır: son fişin özeti (ürün sayısı, toplam) gösterilir, geri alma bütün satırları iptal edip stoğu geri ekler. Ürünler sekmesinin geri alma davranışı değişmez.
- Yeni uç: ay ve gün toplamlarını döner.

## Builder'a bırakılanlar (benim kararım)

- `fis_id` değerinin nasıl üretileceği (ör. fişin ilk satırının `id`'si).
- Eski tek ürünlük `/api/satis` ucunun kaldırılması veya fiş ucuna dönüştürülmesi; testler buna göre güncellenir.
- Toplam ucunun tek yanıtta ay+gün dönmesi veya ikiye bölünmesi.
- Boş sepet sekmesinin kapatılması/sekme sayısı sınırı (öneri: boş sekme "Satışı iptal" ile kapanır, son sekme kalır).
- Ekran yerleşimi ve renkler mevcut `index.html` üslubuyla.
