# Sepet, Bekletme, Alış Fiyatı ve Satış Raporu — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Satışı çok ürünlü listeye (fiş) çevirmek, birden çok satışı altta sekmelerle bekletebilmek, alış fiyatını girilebilir yapmak ve Ürünler sekmesinden açılan ay/gün satış-kâr raporu eklemek.

**Mimari:**
- Sepetler yalnız `index.html`'deki JS değişkenlerinde durur (kapanınca/yenilenince silinir). "SATIŞI BİTİR" tek istekle `POST /api/fis` çağırır; `Magaza.FisKaydet` bütün satırları tek transaction'da yazar.
- `hareket` tablosuna `fis_id`, `alis_kurus` (satış anındaki alış fiyatı), `eski_alis_kurus`, `yeni_alis_kurus` (mal girişinde alış değiştiyse) sütunları eklenir; mevcut `dukkan.db` açılışta `ALTER TABLE` ile güncellenir.
- Rapor sunucuda gün gün hesaplanır (`Magaza.SatisRaporu`), ay gruplaması arayüzde yapılır.

**Teknoloji:** .NET 10, Microsoft.Data.Sqlite, xUnit, düz JS (mevcut yapı).

**Spec:** `docs/superpowers/specs/2026-12-02-sepet-bekletme-gunluk-toplam-design.md` (ana tasarım: `docs/superpowers/specs/2026-11-30-dukkan-uygulamasi-design.md`)

## Genel Kısıtlar

- Para kuruş olarak `long`; arayüzde `180,00` biçimi (`fiyatYaz`).
- Hareket kayıtları silinmez; iptal yalnız `iptal_tarih` doldurularak yapılır.
- Satış ekranında satış toplamı veya kâr **yazmaz** (fişin kendi "TOPLAM"ı hariç).
- Yeni sekme yok: uygulama iki sekmeli kalır (SATIŞ / ÜRÜNLER).
- Bekleyen satışlar veritabanına yazılmaz; program kapanınca silinir.
- Satışta değiştirilen fiyat yalnız o satışa uygulanır; ürünün kayıtlı fiyatı değişmez.
- Kayıtsız barkod satılmaz; pasif ürün sepete eklenmez; stok ≤ 0 ise uyarı verilir ama eklenir.
- Adet sınırı mevcut `AzamiAdet = 100000`. Arayüz metinleri Türkçe.
- Testler: `dotnet test` (kök klasörde). Arayüz saf fonksiyon testleri: sayfa `?test` ile açılınca başlık `TEST TAMAM`.

## İnceleme Odağı

1. **SATIŞI BİTİR'e çift tıklama / sunucu hatası:** İki fiş oluşmamalı; hata olursa sepet olduğu gibi kalmalı. → Görev 5 (`tek()` + sepet yalnız başarıda boşalır; elle kontrol adımı).
2. **Fişte tek geçersiz satır** (ör. arada pasife alınmış ürün): hiçbir satır yazılmamalı, stok değişmemeli. → Görev 3 testi.
3. **Fiyatı elle değiştirilmiş satırda aynı ürünü tekrar okutmak:** Aynı satırın adedi artmalı, girilen fiyat korunmalı. → Görev 5 `?test` vakası.
4. **Eski tek satırlık satış (`fis_id` boş) ve yeni fişten sonra eski fişi geri alma:** Eski satış tek başına geri alınabilmeli; son olmayan fiş reddedilmeli. → Görev 3 testi.
5. **Alış fiyatı sonradan değişince geçmiş kâr:** Eski günlerin kârı değişmemeli; alış fiyatı 0/boş satırlar sayılıp uyarılmalı. → Görev 4 testi.

---

## Dosya Yapısı

```
src/Dukkan/Db.cs        Şema + yeni sütunlar için geçiş (Task 1)
src/Dukkan/Magaza.cs    Alış fiyatı (Task 2), FisKaydet/Son/GeriAl (Task 3), SatisRaporu (Task 4)
src/Dukkan/Api.cs       İstek kayıtları ve uçlar (Task 2-4)
src/Dukkan/index.html   Ürünler: alış + rapor (Task 6), Satış: sepet + sekmeler (Task 5)
tests/Dukkan.Tests/MagazaTests.cs, DbTests.cs (yeni)
```

---

### Task 1: Şemaya yeni sütunlar ve geçiş

**Files:**
- Modify: `src/Dukkan/Db.cs` (`SemaOlustur`)
- Create: `tests/Dukkan.Tests/DbTests.cs`

**Interfaces:**
- Produces: `hareket` tablosunda `fis_id INTEGER NULL`, `alis_kurus INTEGER NULL`, `eski_alis_kurus INTEGER NULL`, `yeni_alis_kurus INTEGER NULL`. `Db.SemaOlustur(c)` hem yeni hem eski (sütunsuz) veritabanında çalışır, tekrar çağrılabilir.

- [ ] **Step 1: Failing test** — `DbTests.SemaOlustur_eski_veritabanina_sutun_ekler_ve_tekrar_calisir`: `:memory:` bağlantıda eski `hareket` tablosunu (bugünkü `CREATE TABLE` metni, yeni sütunlar olmadan) ve `urun` tablosunu elle oluştur, bir hareket satırı ekle; `Db.SemaOlustur(c)` iki kez çağır; `PRAGMA table_info(hareket)` dört yeni sütunu içermeli; eklenen satır hâlâ okunabilmeli (`SELECT COUNT(*)` = 1).
- [ ] **Step 2:** `dotnet test --filter DbTests` → FAIL.
- [ ] **Step 3:** `SemaOlustur` içinde `CREATE TABLE` metnine dört sütunu ekle; ardından her sütun için `PRAGMA table_info(hareket)` ile yoksa `ALTER TABLE hareket ADD COLUMN ...` çalıştır.
- [ ] **Step 4:** `dotnet test` → hepsi PASS.
- [ ] **Step 5:** Commit `feat: hareket tablosuna fiş ve alış sütunları`.

---

### Task 2: Alış fiyatı (yeni ürün, mal girişi, düzenleme, geri alma)

**Files:**
- Modify: `src/Dukkan/Magaza.cs`, `src/Dukkan/Api.cs`, `tests/Dukkan.Tests/MagazaTests.cs`

**Interfaces:**
- Consumes: Task 1 sütunları.
- Produces:
  - `long YeniUrun(string? barkod, string ad, long satisKurus, long? alisKurus = null)`
  - `long MalGirisi(long urunId, long adet, long? yeniFiyatKurus, long? yeniAlisKurus = null)` — `yeniAlisKurus` kayıtlıdan farklıysa `urun.alis_kurus` güncellenir, harekete `eski_alis_kurus`/`yeni_alis_kurus` yazılır.
  - `void Duzenle(long urunId, string? barkod, string ad, long satisKurus, long stok, bool pasif, long? alisKurus)`
  - `GeriAl` mal girişini geri alırken `eski_alis_kurus` doluysa ürünün alış fiyatını geri yükler.
  - Api kayıtları: `UrunYeni(string? Barkod, string Ad, long SatisKurus, long? AlisKurus)`, `UrunGuncel(string? Barkod, string Ad, long SatisKurus, long Stok, bool Pasif, long? AlisKurus)`, `GirisIstek(long UrunId, long Adet, long? YeniFiyatKurus, long? YeniAlisKurus)`.
  - Eksi alış fiyatı → `MagazaHatasi("Fiyat eksi olamaz")`.

- [ ] **Step 1: Failing tests:**
  - `YeniUrun_alis_fiyatini_kaydeder`: `YeniUrun("1","A",18000,9000)` → `Getir(id).AlisKurus == 9000`; alış verilmezse `null`.
  - `MalGirisi_alis_fiyatini_gunceller_geri_alinca_eskiye_doner`: alış 9000 olan ürüne `MalGirisi(id,5,null,9500)` → 9500; `GeriAl(Son("urunler")!.HareketId)` → 9000, stok 0.
  - `Duzenle_alis_fiyatini_degistirir_eksiyi_reddeder`: `Duzenle(..., alisKurus: 7000)` → 7000; `-1` → `MagazaHatasi`.
- [ ] **Step 2:** `dotnet test` → yeni testler FAIL.
- [ ] **Step 3:** Imzaları yukarıdaki gibi değiştir; `Api.cs` kayıtlarını ve `Esle` çağrılarını güncelle; derlemeyi bozan mevcut test çağrılarını düzelt (`Duzenle` artık `alisKurus` alır). `index.html`'deki iki `PUT /api/urun` çağrısına `alisKurus: urun.alisKurus` (aktifleştirmede `u.alisKurus`) ekle — yoksa düzenleme kayıtlı alış fiyatını siler.
- [ ] **Step 4:** `dotnet test` → hepsi PASS.
- [ ] **Step 5:** Commit `feat: alış fiyatı girilebilir`.

---

### Task 3: Fiş kaydı, son fiş ve fiş geri alma

**Files:**
- Modify: `src/Dukkan/Magaza.cs`, `src/Dukkan/Api.cs`, `tests/Dukkan.Tests/MagazaTests.cs`

**Interfaces:**
- Consumes: Task 1 (`fis_id`, `alis_kurus`), Task 2 (`YeniUrun`, `MalGirisi` imzaları).
- Produces:
  - `public record FisSatiri(long UrunId, long Adet, long BirimKurus);`
  - `long FisKaydet(IReadOnlyList<FisSatiri> satirlar)` → fiş no. Tek transaction. Her satır `SatisYap`'taki doğrulamalardan geçer (adet, eksi fiyat, pasif, ürün yok); boş liste → `MagazaHatasi("Satış listesi boş")`. Her satıra `fis_id` = fişin ilk satırının `id`'si ve `alis_kurus` = ürünün o anki `alis_kurus`'u yazılır.
  - `SatisYap` silinir; mevcut `SatisYap` testleri `FisKaydet([new(id, adet, fiyat)])` ile yazılır (davranış aynı kalır).
  - `SonIslem` kaydına iki alan eklenir: `long? FisSatir, long? FisToplamKurus` (satış için fişin satır sayısı ve `Σ adet×birim_kurus`; diğer türlerde `null`). `Son("satis")` en son satış satırını ve fişinin bu iki değerini döner.
  - `GeriAl(hareketId)` satış satırı için: o satırın fişi (`fis_id` boşsa yalnız o satır) en son satış fişi değilse veya iptalse `MagazaHatasi("Sadece son işlem geri alınabilir")`; değilse fişin bütün satırlarını iptal eder, stokları geri ekler. Ürünler sekmesi davranışı değişmez.
  - Api: `POST /api/satis` kaldırılır; `public record FisIstek(List<FisSatiri> Satirlar);` ve `POST /api/fis` → `{ fisId }`.

- [ ] **Step 1: Failing tests:**
  - `FisKaydet_tum_satirlari_yazar_stoklari_duser`: iki ürün (stok 5 ve 3), fiş `[(a,2,1500),(b,1,700)]` → stoklar 3 ve 2; `Son("satis")` → `FisSatir==2`, `FisToplamKurus==3700`.
  - `FisKaydet_bir_satir_gecersizse_hicbiri_yazilmaz`: ikinci ürün pasif → `MagazaHatasi`; birinci ürünün stoğu değişmemiş, `Son("satis")` `null`.
  - `FisKaydet_bos_listeyi_reddeder`.
  - `FisKaydet_satis_anindaki_alis_fiyatini_yazar`: alış 900 olan ürün satılır, sonra `Duzenle` ile alış 1200 yapılır; `SELECT alis_kurus FROM hareket WHERE tur='satis'` = 900 (test kendi bağlantısını tutar).
  - `GeriAl_fisin_tum_satirlarini_iptal_eder`: iki satırlı fiş geri alınınca iki stok da eski haline döner, `Son("satis")!.Iptal`.
  - `GeriAl_eski_fisi_reddeder_fis_idsiz_eski_satisi_alir`: elle `fis_id` boş bir satış satırı ekle (SQL ile, stok düşürerek) → geri alınabilir; sonra iki fiş kaydet, ilkini geri almak `MagazaHatasi`.
- [ ] **Step 2:** `dotnet test` → yeni testler FAIL.
- [ ] **Step 3:** Yukarıdaki arayüzü uygula; mevcut `SatisYap`/`GeriAl` testlerini `FisKaydet`'e çevir.
- [ ] **Step 4:** `dotnet test` → hepsi PASS; `dotnet build src/Dukkan` uyarısız derlenir.
- [ ] **Step 5:** Commit `feat: çok satırlı fiş kaydı ve fiş geri alma`. (Not: Task 5 bitene kadar arayüzdeki eski `SATIŞ YAP` çalışmaz; ara sürüm yayınlanmaz.)

---

### Task 4: Satış raporu (gün gün satış ve kâr)

**Files:**
- Modify: `src/Dukkan/Magaza.cs`, `src/Dukkan/Api.cs`, `tests/Dukkan.Tests/MagazaTests.cs`

**Interfaces:**
- Consumes: Task 3 (`FisKaydet`, `hareket.alis_kurus`).
- Produces:
  - `public record GunToplam(string Gun, long SatisKurus, long KarKurus, long AlissizSatir);` — `Gun` = `yyyy-MM-dd`.
  - `List<GunToplam> SatisRaporu()` — iptal edilmemiş `tur='satis'` satırları, `substr(tarih,1,10)`'a göre gruplanır, en yeni gün önce. `SatisKurus = Σ adet×birim_kurus`; `KarKurus = Σ adet×(birim_kurus − COALESCE(alis_kurus,0))`; `AlissizSatir` = `alis_kurus` boş veya 0 olan satır sayısı.
  - Api: `GET /api/rapor` → `SatisRaporu()`.

- [ ] **Step 1: Failing tests:**
  - `SatisRaporu_gunlere_boler_iptali_saymaz`: üç fiş kaydet; birinin satırlarının `tarih`'ini SQL ile `2026-11-30 23:59:00` yap; sonuncuyu geri al → iki gün döner, en yeni önce, toplamlar iptalsiz.
  - `SatisRaporu_kar_satis_anindaki_alisla_hesaplanir`: alış 1000, satış 2x1500 → kâr 1000; sonra alış 1400 yapılır → rapor kârı hâlâ 1000.
  - `SatisRaporu_alissiz_satirlari_sayar`: alış fiyatsız ürün satılır → `AlissizSatir == 1`, kâr = satış tutarı.
- [ ] **Step 2:** `dotnet test` → FAIL.
- [ ] **Step 3:** Uygula (tek `GROUP BY` sorgusu).
- [ ] **Step 4:** `dotnet test` → PASS.
- [ ] **Step 5:** Commit `feat: gün gün satış ve kâr raporu`.

---

### Task 5: Satış sekmesi — sepet, bekletme sekmeleri, fiş geri alma

**Files:**
- Modify: `src/Dukkan/index.html`

**Interfaces:**
- Consumes: `POST /api/fis` `{ satirlar: [{ urunId, adet, birimKurus }] }` → `{ fisId }`; `GET /api/son?sekme=satis` (`fisSatir`, `fisToplamKurus` alanları); `POST /api/geri-al/{hareketId}`.
- Produces (saf fonksiyonlar, `?test` ile sınanır):
  - `sepeteEkle(sepet, urun)` — `sepet = { satirlar: [{ urunId, ad, adet, birimKurus, stok }] }`; aynı `urunId` varsa `adet++` (fiyat korunur), yoksa `{adet:1, birimKurus: urun.satisKurus}` ile sona ekler.
  - `sepetToplam(sepet)` → `Σ adet×birimKurus`.

Davranış (spec "Satış ekranı" bölümü):
- Durum: `sepetler = [{ no, satirlar }]`, `acik` indeksi; açılışta tek boş sepet "Müşteri 1". `+ Yeni satış` bir sonraki numarayla boş sepet açar ve onu açık yapar.
- Okutma/arama sonucu seçilen ürün (`ac`) Satış sekmesinde artık ürün kartı göstermez; ürünü açık sepete `sepeteEkle` ile ekler, arama kutusunu temizler, odak aramaya döner. Pasif / bulunamadı uyarıları aynen kalır. Stok ≤ 0 ise satırda kırmızı "Stokta yok (stok: N)" yazar.
- Sepet tablosu: Ürün | Adet (input) | Fiyat (input) | Tutar | [x]. Adet/fiyat değişikliği `change` olayında `adetOku`/`fiyatOku` kurallarıyla doğrulanır; geçersizse hata yazılır ve eski değer geri konur. Altında `TOPLAM X TL`, `SATIŞI İPTAL` (kucuk) ve `SATIŞI BİTİR` (buyuk) düğmeleri.
- `SATIŞI BİTİR`: `tek()` ile; `POST /api/fis`; **yalnız başarıda** açık sepet kapanır (başka sepet varsa en son bekleyene geçilir, yoksa yeni boş "Müşteri N"). Sonra `sonYenile()`.
- `SATIŞI İPTAL`: sepet doluysa `confirm('Bu satış silinsin mi?')`; sepeti kapatır (aynı kapanış kuralı). Son kalan sepet kapanmaz, boşalır.
- Alt çubuk (sabit, sayfanın altında): her sepet için `Müşteri N · k ürün · X TL` düğmesi; açık olan koyu mavi (`#1565c0`, beyaz yazı, kalın) ve diğerlerinden belirgin büyük; sonda `+ Yeni satış`. Ürünler sekmesindeyken çubuk gizli. Sekme değiştirmek sepetleri silmez.
- Son işlem satırı: `fisSatir > 1` ise `Son satış: k ürün · X TL`, değilse mevcut biçim. Geri al bütün fişi geri alır.
- `?test` bloğuna vakalar: boş sepete ekleme; aynı ürünü tekrar ekleyince `adet 2`; satırın `birimKurus`'u elle 1200 yapılmışken aynı ürün tekrar eklenince fiyat 1200 kalır; `sepetToplam` iki satırda doğru.

- [ ] **Step 1:** `?test` vakalarını ekle; `sepeteEkle`/`sepetToplam` yokken sayfayı aç → başlık `TEST HATA` (veya hata).
- [ ] **Step 2:** Saf fonksiyonları yaz → uygulamayı çalıştır (`dotnet run --project src/Dukkan`), adresi tarayıcıda `?test` ile aç → `TEST TAMAM`.
- [ ] **Step 3:** Sepet ekranı, alt çubuk, bitir/iptal ve son işlem görünümünü uygula; eski `satisYap`, `SATIŞ YAP` kartı kaldırılır.
- [ ] **Step 4: Elle kontrol** (tarayıcıda, boş test veritabanıyla): iki ürünü sepete ekle → Müşteri 1'i beklet, `+ Yeni satış` → başka ürün ekle → Müşteri 1'e dön, satırlar yerinde → bitir → stok düştü, son işlem "2 ürün"; `SATIŞI BİTİR`'e hızlı çift tıkla → tek fiş; geri al → stoklar döndü; sunucuyu durdurup bitir → hata yazılır, sepet durur. `dotnet test` PASS.
- [ ] **Step 5:** Commit `feat: satış sepeti ve müşteri bekletme`.

---

### Task 6: Ürünler sekmesi — alış fiyatı alanları ve satış raporu penceresi

**Files:**
- Modify: `src/Dukkan/index.html`

**Interfaces:**
- Consumes: Task 2 Api alanları (`alisKurus`, `yeniAlisKurus`), `GET /api/rapor` → `[{ gun, satisKurus, karKurus, alissizSatir }]`.
- Produces: saf fonksiyon `aylaraGrupla(gunler)` → `[{ ay: 'yyyy-MM', satisKurus, karKurus, gunler: [...] }]`, en yeni ay önce.

Davranış:
- Ürün kartında (Ürünler) satış fiyatının yanında `Alış: X TL` (boşsa `Alış: —`).
- Mal girişi: `Yeni alış: [input]` kayıtlı alışla dolu (boşsa boş); değişmişse `yeniAlisKurus` gönderilir, boşsa `null`.
- Yeni ürün formu ve Düzenle formu: `Alış fiyatı` input (boş bırakılabilir → `null`). Pasif aktifleştirme `PUT` çağrısı da `alisKurus: u.alisKurus` gönderir.
- Ürünler sekmesinde arama kutusunun altında küçük `Satış raporu` düğmesi (`kucuk`). Tıklayınca sayfanın üstünde kaplayan bir pencere (Kapat düğmesi + Esc): her ay bir satır `Aralık 2026   Satış X TL   Kâr Y TL`; aya tıklayınca altında günleri açılır: `2 Aralık Salı   X TL   Y TL` ve `alissizSatir > 0` ise turuncu `⚠ N satırda alış fiyatı yok`. Ay/gün adları Türkçe (`toLocaleDateString('tr-TR', ...)`). Veri yoksa `Henüz satış yok`.
- `?test` vakası: üç gün (iki ay) → iki ay, toplamlar doğru, en yeni ay önce.

- [ ] **Step 1:** `aylaraGrupla` için `?test` vakasını ekle → `TEST HATA`.
- [ ] **Step 2:** `aylaraGrupla` yaz → `TEST TAMAM`.
- [ ] **Step 3:** Alış alanları ve rapor penceresini uygula.
- [ ] **Step 4: Elle kontrol:** yeni ürünü alışla ekle → kartta görünür; mal girişinde alışı değiştir → kart güncellenir, geri al → eski alış; birkaç satış yap → Satış raporu: bugün, satış ve kâr doğru; alışsız ürün satınca ⚠ görünür. Satış sekmesinde hiçbir toplam/kâr yazmadığını gör. `dotnet test` PASS.
- [ ] **Step 5:** Commit `feat: alış fiyatı alanları ve satış raporu`.

---

### Task 7: Yayın ve gerçek veriyle kontrol

**Files:** `README.md` (yalnız gerekiyorsa: rapor ve sepet için birer cümle)

- [ ] **Step 1:** `.\yayinla.ps1` → `yayin\Dukkan.exe` oluşur.
- [ ] **Step 2:** Bugünkü aktarılmış deneme veritabanının **kopyasıyla** (eski şema) exe'yi aç → açılış hatası yok, `hareket` tablosunda yeni sütunlar var (geçiş çalıştı).
- [ ] **Step 3:** `dotnet test` → hepsi PASS. README güncellendiyse commit `docs: README sepet ve rapor`.
