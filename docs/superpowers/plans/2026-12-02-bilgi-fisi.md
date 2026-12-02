# Bilgi fişi Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Satış bittikten sonra FİŞ YAZDIR düğmesiyle son satışın bilgi fişini Windows varsayılan yazıcısından (Rongta RP336, 80 mm) basmak.

**Architecture:** `Magaza.FisBilgisi` fişi veritabanından okur. Saf `Fis.FisMetni` işlevi fişi sabit genişlikli satırlara çevirir. `Fis.Yazdir` satırları `PrintDocument` ile basar. `POST /api/fis/{id}/yazdir` bunları birleştirir. `index.html` son fiş numarasını tutar ve düğmeyi gösterir.

**Tech Stack:** .NET 10 (net10.0-windows, WinForms açık), System.Drawing.Printing, SQLite, xUnit, tek dosya index.html.

**Spec:** `docs/superpowers/specs/2026-12-02-bilgi-fisi-design.md`

## Global Constraints

- Yeni NuGet paketi yok.
- Fiş başlığı tam olarak: `Utku Züccaciye`
- Fiş sonu tam olarak: `Bilgi fişidir, mali değeri yoktur`
- Yazıcı: Windows varsayılan yazıcısı, yazıcı seçme ekranı yok.
- Satır genişliği: 42 karakter (80 mm rulo). Yazı tipi: Consolas.
- Tutar biçimi: `fiyatYaz` ile aynı. Kuruş virgülle ve 2 haneli yazılır, binlik ayırıcı yok (`1250` → `12,50`).
- Hatalar `MagazaHatasi` olarak atılır (API bunları 400 + `{hata}` yapar). Fiş basılamazsa satış kaydı etkilenmez.

## Review Focus

- 42 karakterden uzun ürün adı: satır taşmaz, 42 karakterde kesilir. Testi Task 1'de.
- Geri alınmış satış (GeriAl bütün fişi iptal eder): "Fiş bulunamadı" hatası, eski fiş basılmaz. Testi Task 1'de.
- Tamamı iptal edilmiş veresiye fiş ya da var olmayan fiş numarası: "Fiş bulunamadı" hatası. Testi Task 1'de.
- Yazıcı yok ya da sürücü hata veriyor: ekranda kırmızı hata çıkar, sepet ve kayıt bozulmaz. Task 2'de elle kontrol edilir.
- Büyük tutar (ör. 25 × 1.234,50): adet ve tutar satırı 42 karakteri aşmaz. Testi Task 1'de.

---

### Task 1: Fiş verisi ve fiş metni

**Files:**
- Create: `src/Dukkan/Fis.cs`
- Modify: `src/Dukkan/Magaza.cs` (record'lar dosyanın başında, yöntem `FisKaydet`'in yanında)
- Test: `tests/Dukkan.Tests/FisTests.cs`

**Interfaces:**
- Produces:
  - `public record FisKalemi(string Ad, long Adet, long BirimKurus);` (Magaza.cs)
  - `public record FisBilgisi(string Tarih, string? MusteriAd, List<FisKalemi> Kalemler);` (Magaza.cs). `Tarih` veritabanındaki `yyyy-MM-dd HH:mm:ss` metnidir.
  - `public FisBilgisi Magaza.FisBilgisi(long fisId)`: `hareket` tablosunda `fis_id=@f AND iptal_tarih IS NULL` satırları, id sırasıyla. Ürün adı `urun`'dan, müşteri adı `musteri`'den (`musteri_id` NULL ise null) okunur. Satır yoksa `MagazaHatasi("Fiş bulunamadı")` atılır. Diğer okuma yöntemleri gibi `lock (_kilit)` içinde çalışır.
  - `public static class Fis` içinde `public static List<string> FisMetni(FisBilgisi f)`

- [ ] **Step 1: Write the failing tests** (`FisTests.cs`, MagazaTests'teki `Yeni()` kalıbıyla, `Data Source=:memory:`)

```csharp
[Fact] public void FisBilgisi_satirlari_ve_veresiye_musteriyi_doner()
// 2 ürün (ŞİŞE 1250, BARDAK 300), müşteri "Ayşe", FisKaydet(..., musteriId)
// Assert: Kalemler.Count == 2, Kalemler[0] == new FisKalemi("ŞİŞE", 2, 1250), MusteriAd == "Ayşe"

[Fact] public void FisBilgisi_geri_alinan_fis_hata_verir()
// 2 satırlı fiş, GeriAl(fisId) (GeriAl bütün fişi iptal eder)
// FisBilgisi(fisId) -> MagazaHatasi, Message == "Fiş bulunamadı"

[Fact] public void FisBilgisi_iptal_veya_olmayan_fis_hata_verir()
// VeresiyeIptal(fisId) sonrası FisBilgisi(fisId) -> MagazaHatasi, Message == "Fiş bulunamadı"
// FisBilgisi(999) -> aynı hata

[Fact] public void FisMetni_baslik_kalemler_toplam_ve_son_satir()
// f = new FisBilgisi("2026-12-02 15:01:09", null, [new("ŞİŞE", 2, 1250), new("BARDAK", 1, 300)])
// l = Fis.FisMetni(f)
// Assert: l[0].Trim() == "Utku Züccaciye"; l.Contains("02.12.2026 15:01") (başlığın altındaki satırda)
// l içinde "ŞİŞE" satırı ve hemen arkasından "2 x 12,50" ile başlayıp "25,00" ile biten satır
// l içinde "TOPLAM" ile başlayıp "28,00 TL" ile biten satır
// l.Last().Trim() == "Bilgi fişidir, mali değeri yoktur"
// l içinde "Veresiye" yok
// l.All(s => s.Length <= 42)

[Fact] public void FisMetni_veresiyede_musteri_adini_yazar()
// MusteriAd "Ayşe" -> l.Contains("Veresiye: Ayşe")

[Fact] public void FisMetni_uzun_ad_ve_buyuk_tutar_42_karakteri_asmaz()
// Ad = new string('A', 60), Adet 25, BirimKurus 123450
// l.All(s => s.Length <= 42); l içinde "25 x 1234,50" ve "30862,50" geçer
```

- [ ] **Step 2: Run tests, see them fail**

Run: `dotnet test --filter FisTests` (kökten)
Expected: derleme hatası, `FisBilgisi` ve `Fis` tanımlı değil.

- [ ] **Step 3: Implement**

`Magaza.FisBilgisi` yukarıdaki sorguyla. `Fis.FisMetni` şu sırayla satır üretir: ortalanmış başlık, ortalanmış `dd.MM.yyyy HH:mm` tarih, 42 tane `-`, her kalem için ad satırı (42'de kesilir) ve sağa yaslanmış `"{adet} x {birim}"` … `"{tutar}"` satırı, 42 tane `-`, `TOPLAM` … `"{toplam} TL"` (sağa yaslı), müşteri varsa `Veresiye: {ad}`, boş satır, ortalanmış son satır. Tutarı `fiyatYaz` ile aynı biçimde yazan özel bir `Tutar(long kurus)` yardımcısı ekle.

- [ ] **Step 4: Run tests, see them pass**

Run: `dotnet test` (kökten). Expected: hepsi PASS, eski testler dahil.

- [ ] **Step 5: Commit**

```bash
git add src/Dukkan/Fis.cs src/Dukkan/Magaza.cs tests/Dukkan.Tests/FisTests.cs
git commit -m "feat: bilgi fişi verisi ve metni"
```

### Task 2: Yazdırma, API ve FİŞ YAZDIR düğmesi

**Files:**
- Modify: `src/Dukkan/Fis.cs`, `src/Dukkan/Api.cs`, `src/Dukkan/index.html`, `README.md`

**Interfaces:**
- Consumes: `Magaza.FisBilgisi(long)`, `Fis.FisMetni(FisBilgisi)` (Task 1)
- Produces:
  - `public static void Fis.Yazdir(IReadOnlyList<string> satirlar)`
  - `POST /api/fis/{fisId:long}/yazdir` → 204. Hata olursa 400 `{hata}`.

- [ ] **Step 1: `Fis.Yazdir`**

`PrintDocument` varsayılan yazıcıyla kullanılır. `PrintController = new StandardPrintController()` ayarlanır, ekrana "Yazdırılıyor" penceresi çıkmaz. Yazı tipi `new Font("Consolas", 9)`. Satırlar `PrintPage` içinde `e.MarginBounds.Left`'ten değil `0`'dan başlayarak alt alta çizilir. Sayfa tek sayfadır, `HasMorePages = false`. Önce `PrinterSettings.IsValid` kontrol edilir, değilse `MagazaHatasi("Yazıcı bulunamadı")` atılır. `Print()` sırasında çıkan her istisna `MagazaHatasi("Fiş basılamadı: " + e.Message)` olarak yeniden atılır.

- [ ] **Step 2: API**

`Api.cs` içinde `/api/fis` eşlemesinin altına:

```csharp
app.MapPost("/api/fis/{fisId:long}/yazdir", (long fisId) =>
{
    Fis.Yazdir(Fis.FisMetni(m.FisBilgisi(fisId)));
    return Results.NoContent();
});
```

- [ ] **Step 3: Ekran (`index.html`)**

- `let sonFisId = null;`
- `satisBitir`, `/api/fis` yanıtındaki `fisId`'yi `sonFisId`'ye yazar. Bu satış ve veresiye için aynı yoldur.
- `sepeteEkle` çağrılarıyla bir sepete ürün eklenince `sonFisId = null` olur ve ekran yeniden çizilir.
- `ciz()` içinde, satış sekmesinde `sonFisId` doluyken `#hata`'nın altında `<button class="orta" id="fisYazdir">FİŞ YAZDIR</button>` görünür. Tıklama mevcut hata yakalama sarmalayıcısından geçer: `api('POST', '/api/fis/' + sonFisId + '/yazdir')`. Hata kırmızı yazılır. Basarken düğme kaybolmaz, aynı fiş yeniden basılabilir.

- [ ] **Step 4: README**

"Önemli: `dukkan.db`" bölümünden sonra "## Fiş yazıcısı" başlığı ekle. Adımlar:
- Rongta sürücüsü kurulur.
- Windows Ayarlar > Yazıcılar'dan Rongta **varsayılan yazıcı** yapılır.
- Sürücüde kâğıt 80 mm ve "kesme: belge sonunda" ayarlanır.
- Kâğıt boyutu yanlışsa fiş kısa ya da kesik çıkar.

- [ ] **Step 5: Derle ve testleri çalıştır**

Run: `dotnet build` ve `dotnet test` (kökten). Expected: 0 hata, hepsi PASS.

- [ ] **Step 6: Elle kontrol (kullanıcı ya da yazıcısı olan biri)**

1. Programı açın, 2 ürünlük bir satış yapıp SATIŞI BİTİR'e basın. FİŞ YAZDIR görünmeli.
2. FİŞ YAZDIR'a basın. Fişte başlık, tarih, Türkçe harfler, adet × fiyat ve toplam doğru çıkmalı, kâğıt kesilmeli.
3. Bir veresiye satış yapın ve fişini basın. Fişte `Veresiye: <ad>` satırı olmalı.
4. Yazıcının kablosunu çıkarın ya da Windows'ta yazıcı yokken düğmeye basın. Kırmızı hata görünmeli, sonraki satış normal yapılabilmeli.
5. Yeni sepete bir ürün okutun. FİŞ YAZDIR kaybolmalı.

Yazıcı yoksa geliştirme bilgisayarında "Microsoft Print to PDF" varsayılan yapılarak 1-3 kontrol edilebilir. Bu durumda Rongta'da yapılan doğrulama "doğrulanmadı" olarak not edilir.

- [ ] **Step 7: Commit**

```bash
git add src/Dukkan/Fis.cs src/Dukkan/Api.cs src/Dukkan/index.html README.md
git commit -m "feat: FİŞ YAZDIR düğmesi ve yazdırma"
```
