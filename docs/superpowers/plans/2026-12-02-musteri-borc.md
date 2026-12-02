# Müşteri Borç (Veresiye) Defteri — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Müşteri kaydı, satıştan veresiye, açılış borcu, ödeme alma ve borcun ne zamandır durduğuna göre sıralı BORÇ sekmesi.

**Mimari:** Yeni `musteri` ve `borc` tabloları; `hareket`e `musteri_id`. Borç saklanmaz, her istekte hesaplanır (veresiye satış satırları + açılış − ödeme, iptaller hariç). "Ne zamandır" FIFO ile sunucuda (`Magaza`) bulunur. Arayüz mevcut tek `index.html`'e eklenir.

**Teknoloji:** .NET 10, Microsoft.Data.Sqlite, xUnit, düz JS (mevcut yapı).

**Spec:** `docs/superpowers/specs/2026-12-02-musteri-borc-design.md`

## Genel Kısıtlar

- Para kuruş olarak `long`; arayüzde `fiyatYaz` biçimi.
- Kayıtlar silinmez; iptal yalnız `iptal_tarih` doldurularak.
- Tarihler yerel saat, `yyyy-MM-dd HH:mm:ss` (`Simdi()`).
- Normal satış akışı değişmez; satış ekranına yalnız VERESİYE düğmesi ve müşteri seçme kutusu eklenir.
- Ad zorunlu, telefon isteğe bağlı. Müşteri silinmez.
- Hatalar `MagazaHatasi` ile (API 400 + `{hata}` döner, mevcut ara katman).
- Testler: kök klasörde `dotnet test`. Arayüz saf fonksiyon testleri: sayfa `?test` ile açılınca başlık `TEST TAMAM`.

## İnceleme Odağı

1. **Veresiye kutusu açıkken barkod okutulması:** Okutma kutunun arama alanına düşer; sepet değişmez, ürün kaybolmaz, satış kaydedilmez. → Görev 3, elle kontrol adımı.
2. **Müşteri seçimine çift tıklama:** Tek fiş oluşur (`tek()`); hata olursa sepet olduğu gibi kalır. → Görev 3.
3. **Borçtan fazla / 0 / eksi ödeme:** Reddedilir. → Görev 2 testi `OdemeAl_fazla_sifir_eksi_reddedilir`.
4. **Veresiye fişi "geri al" ile iptal edilirse:** Borçtan düşer, detayda görünmez. → Görev 2 testi `GeriAl_veresiye_borctan_duser`.
5. **Açılış tarihi bozuk veya ileri tarih:** Reddedilir. → Görev 2 testi `AcilisBorcu_bozuk_ve_ileri_tarih_reddedilir`.

---

### Görev 1: Müşteri tablosu, müşteri kaydı/arama, veresiye fiş

**Files:**
- Modify: `src/Dukkan/Db.cs` (SemaOlustur), `src/Dukkan/Magaza.cs`, `src/Dukkan/Api.cs`
- Test: `tests/Dukkan.Tests/MagazaTests.cs`, `tests/Dukkan.Tests/DbTests.cs`

**Interfaces:**
- Produces:
  - Şema: `musteri(id INTEGER PRIMARY KEY, ad TEXT NOT NULL, ad_arama TEXT NOT NULL, telefon TEXT NULL, olusturma TEXT NOT NULL)`; `borc(id INTEGER PRIMARY KEY, tarih TEXT NOT NULL, musteri_id INTEGER NOT NULL REFERENCES musteri(id), tur TEXT NOT NULL CHECK (tur IN ('acilis','odeme')), tutar_kurus INTEGER NOT NULL CHECK (tutar_kurus > 0), aciklama TEXT NULL, iptal_tarih TEXT NULL)`; `hareket.musteri_id INTEGER NULL` (mevcut sütun ekleme döngüsüne `"musteri_id"` eklenir; `CREATE TABLE hareket` içine de yazılır).
  - `public record Musteri(long Id, string Ad, string? Telefon);`
  - `public record MusteriOzet(long Id, string Ad, string? Telefon, long BorcKurus, string? BorcTarihi);` (Görev 1'de `BorcTarihi` null döner; Görev 2 doldurur)
  - `Magaza.YeniMusteri(string? ad, string? telefon) -> long` — ad trim, boşsa `"Müşteri adı boş olamaz"`; telefon trim, boşsa NULL.
  - `Magaza.MusteriDuzenle(long id, string? ad, string? telefon)` — aynı doğrulama; yoksa `"Müşteri bulunamadı"`.
  - `Magaza.MusteriAra(string? q) -> List<MusteriOzet>` — boş q → boş liste. q'nun rakamları (boşluk/tire atılmış) en az 3 haneyse `REPLACE(REPLACE(telefon,' ',''),'-','') LIKE %rakamlar%`, değilse `ad_arama LIKE %Normalize(q)%` (`Metin.LikeKacis` ile). Ada göre sıralı, en çok 20. `BorcKurus` hesaplanmış borç.
  - `Magaza.FisKaydet(IReadOnlyList<FisSatiri> satirlar, long? musteriId = null) -> long` — musteriId verilirse müşteri yoksa `"Müşteri bulunamadı"`; bütün satırlara `musteri_id` yazılır.
  - İç yardımcı `long Borc(long musteriId)` = iptalsiz veresiye satış `SUM(adet*birim_kurus)` + iptalsiz açılış − iptalsiz ödeme.
  - API: `public record MusteriIstek(string? Ad, string? Telefon);` `FisIstek(List<FisSatiri> Satirlar, long? MusteriId = null)`. `GET /api/musteri?q=` → MusteriAra; `POST /api/musteri` → `{ id }`; `PUT /api/musteri/{id:long}` → 204; `POST /api/fis` musteriId'yi geçirir.

- [ ] **Step 1: Testleri yaz** (`MagazaTests`):
  - `YeniMusteri_ad_bos_reddedilir`: `"  "` → `MagazaHatasi`.
  - `MusteriAra_ad_turkce_ve_telefon_rakamla`: `YeniMusteri("Işık Yılmaz","0532 111 22 33")`; `MusteriAra("ışık")` tek sonuç; `MusteriAra("1112233")` tek sonuç; `MusteriAra("")` boş.
  - `FisKaydet_veresiye_borca_yazilir_stok_duser`: ürün satış 1000, stok 5 (MalGirisi); `FisKaydet([new(u,2,1000)], mId)`; `MusteriAra("ışık")[0].BorcKurus == 2000`; stok 3. Normal `FisKaydet` (musteriId'siz) borcu değiştirmez.
  - `FisKaydet_olmayan_musteri_reddedilir`: musteriId 999 → `MagazaHatasi`, stok değişmez.
  - `DbTests`: eski şemalı veritabanında `SemaOlustur` sonrası `hareket`te `musteri_id` sütunu var (mevcut sütun-göç testinin kalıbıyla).
- [ ] **Step 2:** `dotnet test` → yeni testler FAIL (derleme hatası/eksik üye).
- [ ] **Step 3:** Şema, kayıtlar, metotlar ve uç noktaları yukarıdaki imzalarla uygula. Her public metot `lock (_kilit)` içinde (mevcut kalıp).
- [ ] **Step 4:** `dotnet test` → hepsi PASS (eski 45 dahil).
- [ ] **Step 5:** Commit: `feat: müşteri kaydı ve veresiye fiş`

### Görev 2: Açılış borcu, ödeme, iptal, borç listesi ve detay

**Files:**
- Modify: `src/Dukkan/Magaza.cs`, `src/Dukkan/Api.cs`
- Test: `tests/Dukkan.Tests/MagazaTests.cs`

**Interfaces:**
- Consumes: Görev 1'in şeması, `Musteri`, `MusteriOzet`, `Borc(id)`.
- Produces:
  - `public record DetaySatiri(string Tarih, string Tur, long? BorcId, long? FisId, string? UrunAd, long? Adet, long TutarKurus, string? Aciklama);` — `Tur`: `"veresiye"` (her satış satırı ayrı, `UrunAd`/`Adet` dolu), `"acilis"`, `"odeme"` (`BorcId` dolu); veresiye satırlarında `FisId` dolu. İptaller listelenmez. Tarih sırasıyla, eşitte id sırasıyla.
  - `public record MusteriDetayi(Musteri Musteri, long BorcKurus, string? BorcTarihi, List<DetaySatiri> Satirlar);`
  - `Magaza.AcilisBorcu(long musteriId, long tutarKurus, string? gun, string? aciklama) -> long` — `gun` `yyyy-MM-dd` (InvariantCulture `TryParseExact`), boşsa bugün; bozuksa `"Tarih geçersiz"`, bugünden ileriyse `"İleri tarih girilemez"`; `tarih = gun + " 00:00:00"`. Tutar ≤0 → `"Tutar sıfırdan büyük olmalı"`, >1.000.000.000 kuruş → `"Tutar çok büyük"`.
  - `Magaza.OdemeAl(long musteriId, long tutarKurus) -> long` — tutar ≤0 aynı hata; `tutar > Borc(id)` → `"Borç {fiyat} TL, fazla ödeme alınamaz"` (fiyat `0,00` biçimi). Tarih `Simdi()`.
  - `Magaza.BorcIptal(long borcId)` — yoksa veya zaten iptalse `"Kayıt bulunamadı"`; `iptal_tarih = Simdi()`. Ödeme iptali borcu artırır, açılış iptali azaltır (eksiye düşebilir, engellenmez).
  - `Magaza.VeresiyeIptal(long fisId)` — kullanıcı kararı 2026-12-02: "son işlem" sınırı olmadan veresiye fişi iptali. Fiş yoksa, veresiye değilse (`musteri_id` NULL) veya zaten iptalse `"Kayıt bulunamadı"`. Tek transaction: fişin her satırının adedi stoka geri eklenir (`GeriAl`'daki satış dalının UPDATE'i), satırlara `iptal_tarih = Simdi()`. Borçtan ve satış raporundan kendiliğinden düşer. API: `POST /api/veresiye-iptal/{fisId:long}` → 204.
  - `Magaza.BorcListesi() -> List<MusteriOzet>` — bütün müşteriler; önce `BorcKurus > 0` olanlar `BorcTarihi` artan (eşitte ad), sonra diğerleri ada göre.
  - `Magaza.MusteriDetay(long id) -> MusteriDetayi`.
  - `MusteriAra` artık `BorcTarihi` de döner.
  - API: `public record OdemeIstek(long TutarKurus);` `public record AcilisIstek(long TutarKurus, string? Gun, string? Aciklama);` `GET /api/borclar`; `GET /api/musteri/{id:long}`; `POST /api/musteri/{id:long}/odeme` → `{ id }`; `POST /api/musteri/{id:long}/acilis` → `{ id }`; `POST /api/borc-iptal/{id:long}` → 204.

**BorcTarihi (FIFO) algoritması** — `string? BorcTarihi(long musteriId)`:
```
kalemler = iptalsiz veresiye fişleri (fis_id başına: tarih, SUM(adet*birim_kurus))
         + iptalsiz açılışlar (tarih, tutar_kurus), tarihe göre artan
kalan = iptalsiz ödemeler toplamı
her kalem için: kalan >= tutar ise kalan -= tutar; değilse return kalem.tarih
return null   // borç yok
```

**Ek (kullanıcı kararı 2026-12-02): satış raporunda kasa ayrımı.** `GunToplam`'a iki alan eklenir: `long VeresiyeKurus` (o günün iptalsiz `musteri_id`'li satış toplamı, `SatisKurus`'un içindedir) ve `long TahsilatKurus` (o gün alınan iptalsiz ödemeler; satışsız ama ödemeli gün de listede çıkar, `SatisKurus` 0). Arayüzde gün satırında ve ay toplamında, değer 0 değilse "Veresiye X TL" ve "Borç ödemesi Y TL" gösterilir (`aylaraGrupla` bu alanları da toplar, `?test`'teki testi güncellenir). Test `SatisRaporu_veresiye_ve_tahsilat_ayri`: aynı gün 1000 peşin + 500 veresiye satış + 200 ödeme → `SatisKurus 1500, VeresiyeKurus 500, TahsilatKurus 200`; yalnız ödeme olan gün → `SatisKurus 0, TahsilatKurus 200`.

- [ ] **Step 1: Testleri yaz:**
  - `OdemeAl_fazla_sifir_eksi_reddedilir`: borç 2000; `OdemeAl(m,2001)`, `(m,0)`, `(m,-5)` → `MagazaHatasi`; `OdemeAl(m,2000)` sonrası borç 0.
  - `AcilisBorcu_bozuk_ve_ileri_tarih_reddedilir`: `"2026-13-01"`, `"abc"`, yarın → hata; `"2026-01-15"` kabul, detayda `Tarih == "2026-01-15 00:00:00"`.
  - `BorcTarihi_odeme_en_eski_kalemden_duser`: açılış 1000 `2026-01-01`, açılış 500 `2026-02-01`; borç tarihi `2026-01-01...`; `OdemeAl(1000)` sonrası `2026-02-01...`; `OdemeAl(500)` sonrası null, borç 0.
  - `BorcListesi_en_eski_borc_ustte_borcsuz_altta`: A açılış `2026-03-01`, B açılış `2026-01-01`, C borçsuz → sıra B, A, C.
  - `BorcIptal_odemeyi_geri_alir_ikinci_kez_reddedilir`.
  - `VeresiyeIptal_eski_fis_stok_ve_borc_geri_gelir`: veresiye fiş (2 ürün), ardından başka bir normal satış; `VeresiyeIptal(fisId)` → stoklar geri geldi, borç 0, normal satış duruyor; ikinci çağrı ve normal fiş id'si → `MagazaHatasi`.
  - `GeriAl_veresiye_borctan_duser`: veresiye fiş, `GeriAl(fisId)` → borç 0, detayda veresiye satırı yok.
  - `MusteriDetay_satirlari_tarih_sirasiyla`: açılış (eski tarih) + veresiye 2 ürünlü fiş + ödeme → 4 satır: acilis, veresiye, veresiye, odeme; veresiye satırlarında `UrunAd` ve `Adet` dolu.
- [ ] **Step 2:** `dotnet test` → yeni testler FAIL.
- [ ] **Step 3:** Yukarıdaki imzaları ve algoritmayı uygula.
- [ ] **Step 4:** `dotnet test` → hepsi PASS.
- [ ] **Step 5:** Commit: `feat: açılış borcu, ödeme, borç listesi ve detay`

### Görev 3: Satış ekranında VERESİYE

**Files:**
- Modify: `src/Dukkan/index.html`

**Interfaces:**
- Consumes: `GET /api/musteri?q=`, `POST /api/musteri {ad, telefon}`, `POST /api/fis {satirlar, musteriId}`.
- Produces: `satisBitir(musteriId = null)` (mevcut fonksiyon parametre alır; başarıda sepet kapanır — mevcut davranış).

- [ ] **Step 1:** `sepetHtml()` düğme satırı: `[SATIŞI İPTAL] [VERESİYE] [SATIŞI BİTİR]` (`id="veresiye"`, `kucuk` sınıfı değil orta boy; BİTİR en büyük kalır). Sepet boşsa VERESİYE de BİTİR gibi davranır (sunucu `"Satış listesi boş"` döner).
- [ ] **Step 2:** `#rapor` kalıbında `#veresiyeKutu` penceresi: başlık "Veresiye — müşteri seç", arama kutusu (`#vAra`, açılınca odak burada), sonuç listesi (ad · telefon · borç TL), "+ Yeni müşteri" (ad, telefon alanları + Kaydet), Vazgeç. Arama 250 ms beklemeli (`adAra` kalıbı), `/api/musteri?q=`. Satıra tıklama `tek(() => satisBitir(id))` ve başarıda kutu kapanır; hata kutuda yazar, sepet kalır. Yeni müşteri: `POST /api/musteri` sonra aynı `satisBitir(id)`.
  "+ Yeni müşteri" her zaman görünür; aynı telefon/ad denetimi yapılmaz (kullanıcı kararı: çift kayıt olmayacağı varsayılır). Sonuçlarda borç gösterilir (kullanıcı kararı).
- [ ] **Step 3:** Kutu açıkken: Esc yalnız kutuyu kapatır (rapor penceresindeki capture dinleyicisi kalıbı); ana `#ara`'ya odak gitmez (`odak()` kutu açıksa `#vAra`'ya odaklar); okutucunun Enter'ı kutu içinde satış kaydetmez.
- [ ] **Step 4:** `dotnet run` ile elle kontrol: (a) 2 ürünlü sepet → VERESİYE → "ışı" yaz → müşteri seç → sepet kapandı, BORÇ'ta (Görev 4 öncesi `GET /api/musteri/{id}` ile) borç doğru. (b) Kutu açıkken barkod okut/yaz+Enter → sepet değişmedi, satış kaydedilmedi. (c) Müşteriye hızlı çift tıklama → tek fiş. (d) Esc → kutu kapandı, sepet aynı. (e) Normal BİTİR değişmeden çalışıyor. `?test` → `TEST TAMAM`.
- [ ] **Step 5:** Commit: `feat: satış ekranında veresiye`

### Görev 4: BORÇ sekmesi

**Files:**
- Modify: `src/Dukkan/index.html`

**Interfaces:**
- Consumes: `GET /api/borclar`, `GET /api/musteri?q=`, `GET /api/musteri/{id}`, `POST /api/musteri`, `PUT /api/musteri/{id}`, `POST /api/musteri/{id}/odeme`, `POST /api/musteri/{id}/acilis`, `POST /api/borc-iptal/{id}`.
- Produces: saf fonksiyon `gunFarki(tarih: string, bugun: Date) -> number` (tarihin günü ile bugün arası tam gün), `?test` bloğunda test edilir.

- [ ] **Step 1:** `?test` bloğuna `gunFarki('2026-11-30 15:00:00', new Date('2026-12-02T09:00:00')) === 2` ve aynı gün `=== 0` testleri; sayfa `?test` → `TEST HATA` (fonksiyon yok).
- [ ] **Step 2:** Üçüncü sekme düğmesi `BORÇ` (`id="t-borc"`). `sekmeDegis('borc')`: `#ara`, `#son`, `#cubuk`, `#raporSatir` gizli; `sonYenile()` borç sekmesinde istek atmaz; `#alan`'a borç ekranı çizilir. Diğer sekmelere dönünce `#ara`/`#son` geri görünür.
- [ ] **Step 3:** Liste ekranı: arama kutusu (boşken `/api/borclar`, yazınca `/api/musteri?q=`), "Toplam alacak: X TL" (pozitif borçların toplamı), "+ Yeni müşteri". Satır: `Ad · telefon · X TL · N gündür` (`BorcTarihi` null ise gün yazılmaz; borç 0 satırlar soluk).
- [ ] **Step 4:** Detay ekranı (satıra tıklayınca): ad, telefon, "Borç: X TL", "Geri" düğmesi; satırlar tablo halinde: tarih (gün.ay.yıl saat:dk), açıklama (veresiye: `UrunAd × Adet`; açılış: "Açılış borcu" + aciklama; ödeme: "Ödeme"), tutar (ödeme eksi işaretli). Veresiye satırları fiş başına gruplanır (tarih başlığı + ürün satırları + fiş toplamı) ve her fişte **İptal** (`confirm('Bu veresiye satış iptal edilsin mi? Stok geri eklenir.')`, `POST /api/veresiye-iptal/{fisId}`). Açılış/ödeme satırında **İptal** (`confirm('Bu kayıt iptal edilsin mi?')`). Düğmeler: **Ödeme al** (tutar), **Açılış borcu ekle** (tutar, tarih `type="date"` varsayılan bugün, açıklama), **Düzenle** (ad, telefon). Her işlemden sonra detay yeniden yüklenir; hatalar `hataYaz`. Tüm gönderimler `tek()` ile.
- [ ] **Step 5:** Elle kontrol (`dotnet run`): açılış borcu eski tarihle → listede "N gündür" doğru; kısmi ödeme → borç düştü, gün değişmedi/ilerledi (FIFO); fazla ödeme → hata yazısı; ödeme iptal → borç geri geldi; liste sırası en eski üstte; SATIŞ'a dönünce okutma normal çalışıyor. `?test` → `TEST TAMAM`.
- [ ] **Step 6:** Commit: `feat: BORÇ sekmesi`

### Görev 5: Günlük otomatik yedek

Kullanıcı kararı (2026-12-02): günde 1 kopya, son 10 kopya kalır.

**Files:**
- Create: `src/Dukkan/Yedek.cs`
- Modify: `src/Dukkan/Program.cs` (veritabanı açıldıktan sonra çağrı), `README.md` ("Yedek yoktur" satırı yerine yedek klasörü ve geri yükleme: program kapalıyken kopyayı `dukkan.db` adıyla yerine koy); ayrıca yeni "Güncelleme adımları" bölümü (kullanıcı kararı 2026-12-02): yeni sürümden önce çalışan `Dukkan.exe` ve `dukkan.db` `eski-surum\yyyy-MM-dd\` klasörüne kopyalanır, yeni exe konur, sorun çıkarsa program kapatılıp yalnız exe geri konur; db yalnız program hiç açılmıyorsa (o arada yapılan satışlar silineceği için) — uygulama sırasında yönetici kararı, kullanıcıya bildirildi
- Test: `tests/Dukkan.Tests/YedekTests.cs`

**Interfaces:**
- Produces: `public static class Yedek { public static string? Al(SqliteConnection c, string klasor, DateTime bugun, int tut = 10); }` — klasörü oluşturur; `dukkan-yyyy-MM-dd.db` bugün için zaten varsa hiçbir şey yapmaz ve null döner; yoksa `c.BackupDatabase(hedef)` (açık bağlantıyla güvenli kopya) ile yazar, sonra `dukkan-*.db` dosyalarından ada göre en yeni `tut` tanesi dışındakileri siler, yazılan yolu döner. Hata programın açılmasını engellemez: Program.cs çağrıyı try/catch içinde yapar: hata olursa program açılmaya devam eder ve `MessageBox` ile "Yedek alınamadı: <mesaj>" bir kez gösterilir (yedek alınamaması satışı durdurmamalı ama fark edilmeli).
- Klasör: `Path.Combine(AppContext.BaseDirectory, "yedek")`.

- [ ] **Step 1:** Testler: `Al_gunde_bir_kez_yazar` (aynı gün ikinci çağrı null, dosya sayısı 1; kopya açılınca `urun` tablosundaki satır sayısı kaynakla aynı); `Al_son_10_kopyayi_tutar` (12 farklı gün için çağır → 10 dosya, en eski 2 gün yok).
- [ ] **Step 2:** `dotnet test` → FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** `dotnet test` → PASS. Exe'yi bir kez çalıştır, `yedek\dukkan-<bugün>.db` oluştu.
- [ ] **Step 5:** Commit: `feat: günlük otomatik yedek`
