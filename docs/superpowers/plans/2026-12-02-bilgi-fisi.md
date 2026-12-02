# Bilgi fişi Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Satış bittikten sonra FİŞ YAZDIR düğmesiyle son satışın bilgi fişini Windows varsayılan yazıcısından (Rongta RP336, 80 mm) basmak.

**Architecture:** `Magaza.FisKalemleri` fişin satırlarını veritabanından okur. Saf `Fis.FisMetni` işlevi bunları sabit genişlikli satırlara çevirir. `Fis.Yazdir` satırları `PrintDocument` ile basar. `POST /api/fis/{id}/yazdir` bunları birbirine bağlar. `index.html` son fiş numarasını tutar ve düğmeyi gösterir.

**Tech Stack:** .NET 10 (net10.0-windows, WinForms açık), System.Drawing.Printing, SQLite, xUnit, tek dosya index.html.

**Spec:** `docs/superpowers/specs/2026-12-02-bilgi-fisi-design.md`

**Kullanıcı kararı (2026-12-02, plandan sonra):** Fişe veresiye müşterisinin adı yazılmaz. Testler 4 tane. Tek görev ve tek inceleme.

## Global Constraints

- Yeni NuGet paketi yok.
- Fiş başlığı tam olarak: `Utku Züccaciye`
- Fiş sonu tam olarak: `Bilgi fişidir, mali değeri yoktur`
- Yazıcı: Windows varsayılan yazıcısı, yazıcı seçme ekranı yok.
- Satır genişliği: 42 karakter (80 mm rulo). Yazı tipi: Consolas.
- Tutar biçimi: `fiyatYaz` ile aynı. Kuruş virgülle ve 2 haneli yazılır, binlik ayırıcı yok (`1250` → `12,50`).
- Hatalar `MagazaHatasi` olarak atılır (API bunları 400 + `{hata}` yapar). Fiş basılamazsa satış kaydı etkilenmez.

## Review Focus

- 42 karakterden uzun ürün adı ya da büyük tutar: satır taşmaz. Test aşağıda.
- Geri alınmış satış (GeriAl bütün fişi iptal eder) ya da olmayan fiş numarası: "Fiş bulunamadı" hatası. Test aşağıda.
- Yazıcı yok ya da sürücü hata veriyor: ekranda kırmızı hata çıkar, sepet ve kayıt bozulmaz. Elle kontrol edilir.

---

### Task 1: Bilgi fişi

**Files:**
- Create: `src/Dukkan/Fis.cs`, `tests/Dukkan.Tests/FisTests.cs`
- Modify: `src/Dukkan/Magaza.cs`, `src/Dukkan/Api.cs`, `src/Dukkan/index.html`, `README.md`

**Interfaces:**
- `public record FisKalemi(string Ad, long Adet, long BirimKurus);` (Magaza.cs, diğer record'ların yanında)
- `public (string Tarih, List<FisKalemi> Kalemler) Magaza.FisKalemleri(long fisId)`: `hareket` tablosundan `fis_id=@f AND iptal_tarih IS NULL` satırlarını id sırasıyla okur. Ürün adı `urun`'dan gelir. `Tarih` veritabanındaki `yyyy-MM-dd HH:mm:ss` metnidir. Satır yoksa `MagazaHatasi("Fiş bulunamadı")` atar. Diğer yöntemler gibi `lock (_kilit)` içinde çalışır.
- `public static List<string> Fis.FisMetni(string tarih, IReadOnlyList<FisKalemi> kalemler)`
- `public static void Fis.Yazdir(IReadOnlyList<string> satirlar)`
- `POST /api/fis/{fisId:long}/yazdir` → 204

- [ ] **Step 1: Failing tests** (`FisTests.cs`; `Yeni()` yardımcısı MagazaTests'teki gibi `Data Source=:memory:` ile)

```csharp
[Fact] public void FisKalemleri_satis_satirlarini_doner()
// ŞİŞE 1250 ve BARDAK 300 ürünleri; FisKaydet([ (şişe,2,1250), (bardak,1,300) ])
// Assert: Kalemler == [new("ŞİŞE",2,1250), new("BARDAK",1,300)]; Tarih 19 karakter

[Fact] public void FisKalemleri_geri_alinmis_veya_olmayan_fis_hata_verir()
// GeriAl(fisId) sonrası FisKalemleri(fisId) -> MagazaHatasi "Fiş bulunamadı"; FisKalemleri(999) -> aynı

[Fact] public void FisMetni_baslik_kalemler_toplam_ve_son_satir()
// l = Fis.FisMetni("2026-12-02 15:01:09", [new("ŞİŞE",2,1250), new("BARDAK",1,300)])
// l[0].Trim()=="Utku Züccaciye"; l.Any(s=>s.Trim()=="02.12.2026 15:01")
// "ŞİŞE" satırının hemen ardından gelen satır "2 x 12,50" içerir ve "25,00" ile biter
// bir satır "TOPLAM" ile başlar ve "28,00 TL" ile biter
// l.Last().Trim()=="Bilgi fişidir, mali değeri yoktur"

[Fact] public void FisMetni_uzun_ad_ve_buyuk_tutar_42_karakteri_asmaz()
// [new(new string('A',60), 25, 123450)] -> l.All(s=>s.Length<=42); "25 x 1234,50" ve "30862,50" geçer
```

- [ ] **Step 2:** Kök dizinde `dotnet test --filter FisTests` çalıştır. Beklenen: derleme hatası, çünkü bu adları tanımlayan kod henüz yok.

- [ ] **Step 3: Veri ve metin**

`FisMetni` satırları şu sırayla üretir:
1. Ortalanmış başlık.
2. Ortalanmış `dd.MM.yyyy HH:mm` tarih.
3. 42 tane `-`.
4. Her kalem için iki satır: ad (42 karakterde kesilir), sonra sağa yaslı `"{adet} x {birim}"` … `"{tutar}"`.
5. 42 tane `-`.
6. `TOPLAM` … `"{toplam} TL"`, sağa yaslı.
7. Boş satır.
8. Ortalanmış son satır.

Tutarlar özel bir `Tutar(long kurus)` yardımcısıyla `fiyatYaz` biçiminde yazılır.

- [ ] **Step 4:** Kökte `dotnet test` çalıştır. Beklenen: hepsi PASS.

- [ ] **Step 5: `Fis.Yazdir` ve API**

- `PrintDocument` varsayılan yazıcıyla çalışır. `PrintController = new StandardPrintController()` olur, böylece "Yazdırılıyor" penceresi çıkmaz.
- Yazı tipi `Consolas` 9. Satırlar x=0'dan başlayarak alt alta çizilir. Tek sayfa basılır.
- `PrinterSettings.IsValid` değilse `MagazaHatasi("Yazıcı bulunamadı")` atılır.
- `Print()` sırasında çıkan istisna `MagazaHatasi("Fiş basılamadı: " + e.Message)` olarak yeniden atılır.
- `Api.cs` içinde `/api/fis` eşlemesinin altına:

```csharp
app.MapPost("/api/fis/{fisId:long}/yazdir", (long fisId) =>
{
    var (tarih, kalemler) = m.FisKalemleri(fisId);
    Fis.Yazdir(Fis.FisMetni(tarih, kalemler));
    return Results.NoContent();
});
```

- [ ] **Step 6: Ekran (`index.html`)**

- `let sonFisId = null;` tanımlanır.
- `satisBitir`, `/api/fis` yanıtındaki `fisId`'yi `sonFisId`'ye yazar. Veresiye satış da bu yoldan geçer.
- Bir sepete ürün eklenince `sonFisId = null` olur.
- Satış sekmesinde `sonFisId` doluyken `#hata`'nın altında `<button class="orta" id="fisYazdir">FİŞ YAZDIR</button>` görünür.
- Tıklama, mevcut hata yakalayan sarmalayıcıdan geçer ve `api('POST', '/api/fis/' + sonFisId + '/yazdir')` çağırır.
- Basınca düğme kaybolmaz, aynı fiş yeniden basılabilir.

- [ ] **Step 7: README**

"Önemli: `dukkan.db`" bölümünden sonra "## Fiş yazıcısı" başlığı açılır. İçindeki adımlar:
- Rongta sürücüsü kurulur.
- Windows Ayarlar > Yazıcılar bölümünden Rongta **varsayılan yazıcı** yapılır.
- Sürücüde kâğıt 80 mm, kesme "belge sonunda" seçilir.
- Kâğıt boyutu yanlışsa fiş kısa ya da kesik çıkar.

- [ ] **Step 8:** Kökte `dotnet build` ve `dotnet test` çalıştır. Beklenen: 0 hata, testlerin hepsi PASS.

- [ ] **Step 9: Elle kontrol (yazıcının başında)**

1. 2 ürünlük bir satış yapın ve SATIŞI BİTİR'e basın. FİŞ YAZDIR düğmesi görünmeli.
2. FİŞ YAZDIR'a basın. Fişte başlık, tarih, Türkçe harfler, adet × fiyat ve toplam doğru çıkmalı, kâğıt kesilmeli.
3. Yazıcı yokken düğmeye basın. Kırmızı hata çıkmalı ve sonraki satış normal yapılabilmeli.
4. Yeni sepete bir ürün okutun. Düğme kaybolmalı.

- [ ] **Step 10: Commit**

```bash
git add src/Dukkan/Fis.cs src/Dukkan/Magaza.cs src/Dukkan/Api.cs src/Dukkan/index.html README.md tests/Dukkan.Tests/FisTests.cs
git commit -m "feat: bilgi fişi (FİŞ YAZDIR)"
```
