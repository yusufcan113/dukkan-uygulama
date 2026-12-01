# Dükkan Uygulaması — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Tek .exe olarak çalışan, iki sekmeli (Satış / Ürünler) stok + satış uygulaması ve eski veritabanından ürün aktarımı.

**Mimari:**
- Tek bir .NET projesi hem ASP.NET Core minimal API'yi `127.0.0.1` üzerinde rastgele bir portta başlatır, hem de bir WinForms penceresi içinde WebView2 ile o adresi açar. Pencere kapanınca sunucu durur.
- İş kuralları tek bir sınıfta (`Magaza`) toplanır. Veri erişimi Microsoft.Data.Sqlite ile düz SQL'dir.
- Arayüz, exe'ye gömülü tek bir `index.html` dosyasıdır (düz JS, framework yok).

**Teknoloji:**
- .NET 10 (LTS), `Microsoft.NET.Sdk.Web` + `UseWindowsForms`
- Microsoft.Data.Sqlite
- Microsoft.Web.WebView2
- xUnit
- Aktarım için PowerShell + sqlcmd + LocalDB

**Spec:** `docs/superpowers/specs/2026-11-30-dukkan-uygulamasi-design.md`

## Genel Kısıtlar

- **Hedef ortam:** Windows 11, tek bilgisayar, tek kullanıcı. Publish: `win-x64`, self-contained, single-file. WebView2 Runtime pakete gömülmez.
- **Para:** Tüm tutarlar kuruş olarak `long` tutulur. Arayüzde `180,00` biçiminde gösterilir.
- **Stok:** `long` (64-bit), eksi olabilir. Eski veride ±8.69e12 değerler var.
- **Barkod:** Boş olabilir (`NULL`) ve tekil değildir. Aktarımda değiştirilmez.
- **Hareketler:** Kayıtlar asla silinmez, yalnızca `iptal_tarih` doldurularak iptal edilir.
- **Stok değişimi:** Stok her zaman bir hareket kaydıyla değişir. Tek istisna yeni ürün oluşturmaktır (stok 0 başlar).
- **Fiyat değişikliği:** Satışta değiştirilen fiyat sadece o satışa uygulanır; ürünün kayıtlı fiyatı değişmez.
- **Kapsam dışı:** Sepet, iade, rapor, fatura, yazarkasa, çoklu kullanıcı, yedekleme.
- **Dil:** Arayüz metinleri Türkçe.
- **Veritabanı:** `dukkan.db`, exe'nin bulunduğu klasörde durur (`AppContext.BaseDirectory`).

## İnceleme Odağı

Spec'te açıkça geçmeyen ama kullanıcıyı en çok etkileyebilecek durumlar. Her birinin testi ilgili görevde var.

1. **Türkçe harflerle arama:** "ıspanak", "IŞIK", "işık" yazan kullanıcı "IŞIK" ürününü bulmalı. Bunu Görev 1 (`Normalize`) ve Görev 2 test eder.
2. **Arama metninde `%` veya `_`:** Örneğin "%50 İNDİRİM" ya da "A_B" aranırsa, bu karakterler joker gibi davranmamalı, harfiyen aranmalı. Bunu Görev 2 test eder.
3. **Fiyat girişi:** "180", "180,5", "180,50" ve "180.50" hepsi 18050 kuruş olmalı. "abc", boş veya eksi değer hata vermeli. Bunu Görev 6'daki `fiyatOku` testi yapar.
4. **Geri al ile araya giren işlem:** Ürünler sekmesinde stok 10→5 düzeltilir, sonra Satış sekmesinden 2 satılır (stok 3), sonra düzeltme geri alınır. Sonuç 8 olmalı, 10 değil. Bunu Görev 4 test eder.
5. **Aktarımı yanlışlıkla canlı veritabanının üstüne çalıştırmak:** Hedef dosya varsa aktarım durmalı ve hiçbir şey silmemeli. Bunu Görev 7 test eder.

---

## Dosya Yapısı

```
Dukkan.slnx
src/Dukkan/
  Dukkan.csproj        Web SDK + WinForms, net10.0-windows, WinExe
  Program.cs           Giriş: --aktar modu veya sunucu + pencere
  Db.cs                Bağlantı açma, şema oluşturma
  Metin.cs             Türkçe normalizasyon, LIKE kaçışı
  Magaza.cs            Tüm iş kuralları (arama, satış, giriş, düzenleme, geri al)
  Api.cs               Minimal API uçları → Magaza
  AnaPencere.cs        WinForms Form + WebView2
  Aktarim.cs           --aktar: TSV → SQLite + rapor
  index.html           Arayüz (EmbeddedResource)
tests/Dukkan.Tests/
  Dukkan.Tests.csproj
  MetinTests.cs
  MagazaTests.cs
  AktarimTests.cs
aktarim/aktar.ps1      Eski .mdf kopyasını attach eder, TSV üretir, --aktar'ı çağırır
```

---

### Task 1 (Görev 1): Proje iskeleti, şema, Türkçe normalizasyon

**Dosyalar:**
- Oluştur: `Dukkan.slnx`, `src/Dukkan/Dukkan.csproj`, `src/Dukkan/Db.cs`, `src/Dukkan/Metin.cs`, `src/Dukkan/Program.cs` (geçici, boş `Main`)
- Test: `tests/Dukkan.Tests/MetinTests.cs`

**Arayüzler:**
- Üretir:
  - `static class Db { static SqliteConnection Ac(string baglantiMetni); static void SemaOlustur(SqliteConnection c); }`
  - `static class Metin { static string Normalize(string s); static string LikeKacis(string s); }`

- [ ] **Adım 1: İskeleti kur**

```powershell
dotnet new sln -n Dukkan
dotnet new web -n Dukkan -o src/Dukkan -f net10.0
dotnet new xunit -n Dukkan.Tests -o tests/Dukkan.Tests -f net10.0
dotnet sln add src/Dukkan tests/Dukkan.Tests
dotnet add src/Dukkan package Microsoft.Data.Sqlite
dotnet add src/Dukkan package Microsoft.Web.WebView2
dotnet add tests/Dukkan.Tests reference src/Dukkan
```

`Dukkan.csproj` ayarları:
- `TargetFramework=net10.0-windows`, `OutputType=WinExe`, `UseWindowsForms=true`, `Nullable=enable`
- `RuntimeIdentifier=win-x64`, `SelfContained=true`, `PublishSingleFile=true`
- `IncludeNativeLibrariesForSelfExtract=true` (SQLite native kütüphanesi için)
- `<EmbeddedResource Include="index.html" LogicalName="index.html" />`
- Şablonun ürettiği `appsettings*.json` ve `Properties/launchSettings.json` dosyalarını sil.

Test projesi: `TargetFramework=net10.0-windows`.

- [ ] **Adım 2: Başarısız testleri yaz** (`MetinTests.cs`)

```csharp
[Theory]
[InlineData("ışık", "IŞIK")]
[InlineData("Işık", "IŞIK")]
[InlineData("istanbul", "İSTANBUL")]
[InlineData("  rose  leğen ", "ROSE LEĞEN")]
public void Normalize_turkce_buyuk_harf_ve_bosluk(string girdi, string beklenen)
    => Assert.Equal(beklenen, Metin.Normalize(girdi));

[Fact]
public void LikeKacis_joker_karakterleri_kacirir()
    => Assert.Equal(@"\%50 A\_B \\", Metin.LikeKacis(@"%50 A_B \"));

[Fact]
public void SemaOlustur_iki_kez_calisinca_hata_vermez()
{
    using var c = Db.Ac("Data Source=:memory:");
    Db.SemaOlustur(c);
    Db.SemaOlustur(c);
}
```

- [ ] **Adım 3: Testin başarısız olduğunu gör**

Çalıştır: `dotnet test`
Beklenen: derleme hatası (`Metin`, `Db` yok).

- [ ] **Adım 4: Kodu yaz**

`Metin.Normalize`:
- `CultureInfo("tr-TR")` ile büyük harfe çevirir.
- Baştaki ve sondaki boşlukları kırpar.
- Ardışık boşlukları teke indirir.

`Metin.LikeKacis`: Önce `\` karakterini, sonra `%` ve `_` karakterlerini `\` ile kaçırır.

`Db.Ac`: Bağlantıyı açar ve `PRAGMA foreign_keys=ON` çalıştırır.

`Db.SemaOlustur` (`CREATE TABLE IF NOT EXISTS`):

```sql
CREATE TABLE IF NOT EXISTS urun (
  id INTEGER PRIMARY KEY,
  barkod TEXT NULL,
  ad TEXT NOT NULL,
  ad_arama TEXT NOT NULL,
  satis_kurus INTEGER NOT NULL,
  alis_kurus INTEGER NULL,
  stok INTEGER NOT NULL,
  pasif INTEGER NOT NULL DEFAULT 0,
  eski_kod TEXT NULL
);
CREATE INDEX IF NOT EXISTS ix_urun_barkod ON urun(barkod);
CREATE TABLE IF NOT EXISTS hareket (
  id INTEGER PRIMARY KEY,
  tarih TEXT NOT NULL,              -- yerel saat, 'yyyy-MM-dd HH:mm:ss'
  urun_id INTEGER NOT NULL REFERENCES urun(id),
  tur TEXT NOT NULL CHECK (tur IN ('satis','giris','duzeltme')),
  adet INTEGER NULL,                -- satis, giris
  birim_kurus INTEGER NULL,         -- satis
  eski_stok INTEGER NULL,           -- duzeltme
  yeni_stok INTEGER NULL,           -- duzeltme
  eski_fiyat_kurus INTEGER NULL,    -- giris ile fiyat değiştiyse
  yeni_fiyat_kurus INTEGER NULL,
  iptal_tarih TEXT NULL
);
```

- [ ] **Adım 5: Testlerin geçtiğini gör**

Çalıştır: `dotnet test`
Beklenen: Tüm testler geçer.

- [ ] **Adım 6: Commit**

```powershell
git add -A; git commit -m "feat: proje iskeleti, şema ve Türkçe normalizasyon"
```

---

### Task 2 (Görev 2): Arama (ad + barkod)

**Dosyalar:**
- Oluştur: `src/Dukkan/Magaza.cs`
- Test: `tests/Dukkan.Tests/MagazaTests.cs`

**Arayüzler:**
- Kullanır: `Db.Ac`, `Db.SemaOlustur`, `Metin.Normalize`, `Metin.LikeKacis`
- Üretir:
  - `record Urun(long Id, string? Barkod, string Ad, long SatisKurus, long? AlisKurus, long Stok, bool Pasif);`
  - `class MagazaHatasi(string mesaj) : Exception(mesaj);`
  - `class Magaza(SqliteConnection c)`:
    - `List<Urun> AdaGoreAra(string metin, int limit = 50)`
    - `List<Urun> BarkodlaBul(string barkod)`
    - `Urun Getir(long id)`
    - `long YeniUrun(string? barkod, string ad, long satisKurus)`
- **Eşzamanlılık:** Her public metot tek bir `lock` içinde çalışır, çünkü bağlantı paylaşılıyor ve Kestrel istekleri paralel gelebilir.

- [ ] **Adım 1: Başarısız testleri yaz**

Test yardımcısı: `Magaza Yeni()` → `:memory:` bağlantısı açar, şemayı kurar, `new Magaza(c)` döner.

```csharp
[Fact]
public void AdaGoreAra_turkce_harf_ve_kucuk_harf_duyarsiz()
{
    var m = Yeni(); m.YeniUrun(null, "IŞIK LAMBASI", 1000);
    Assert.Single(m.AdaGoreAra("ışık"));
    Assert.Single(m.AdaGoreAra("lamba"));
}

[Fact]
public void AdaGoreAra_joker_karakterleri_harfiyen_arar()
{
    var m = Yeni(); m.YeniUrun(null, "A_B KUTU", 100); m.YeniUrun(null, "AXB KUTU", 100);
    Assert.Equal("A_B KUTU", Assert.Single(m.AdaGoreAra("a_b")).Ad);
}

[Fact]
public void AdaGoreAra_pasifleri_getirmez_BarkodlaBul_getirir()
{
    var m = Yeni(); var id = m.YeniUrun("869", "LEĞEN", 100);
    m.Duzenle(id, "869", "LEĞEN", 100, 0, pasif: true);   // Görev 3'te yazılır
    Assert.Empty(m.AdaGoreAra("leğen"));
    Assert.True(Assert.Single(m.BarkodlaBul("869")).Pasif);
}

[Fact]
public void BarkodlaBul_tekrar_eden_barkodda_hepsini_doner()
{
    var m = Yeni(); m.YeniUrun("8699120035539", "A", 1); m.YeniUrun("8699120035539", "B", 1);
    Assert.Equal(2, m.BarkodlaBul("8699120035539").Count);
}

[Fact]
public void YeniUrun_bos_barkodu_null_kaydeder_bos_adi_reddeder()
{
    var m = Yeni();
    Assert.Null(m.Getir(m.YeniUrun("  ", "X", 1)).Barkod);
    Assert.Throws<MagazaHatasi>(() => m.YeniUrun(null, "  ", 1));
    Assert.Throws<MagazaHatasi>(() => m.YeniUrun(null, "X", -1));
}
```

Not: `AdaGoreAra_pasifleri_getirmez...` testi `Duzenle` metodunu kullanıyor. Bu yüzden bu test Görev 3'ün Adım 5'ine kadar kırmızı kalır. Görev 2'de bu testi `[Fact(Skip="Görev 3")]` ile işaretle, Görev 3'te `Skip`'i kaldır.

- [ ] **Adım 2: Çalıştır, başarısız olduğunu gör** — `dotnet test`. Beklenen: derleme hatası.

- [ ] **Adım 3: Kodu yaz**

`AdaGoreAra`:
- Boş metin için boş liste döner.
- SQL: `WHERE pasif=0 AND ad_arama LIKE @p ESCAPE '\'` ve `@p = '%' + LikeKacis(Normalize(metin)) + '%'`.
- Sıralama: `ORDER BY ad`, sonra `LIMIT`.

`BarkodlaBul`: Birebir eşleşme arar (`barkod = @b`), pasifler dahil. Girdinin baştaki ve sondaki boşluklarını kırpar.

`YeniUrun`:
- Adı kırpar; boşsa `MagazaHatasi("Ürün adı boş olamaz")` fırlatır.
- `satisKurus < 0` ise `MagazaHatasi("Fiyat eksi olamaz")` fırlatır.
- Barkod boş ya da sadece boşluksa `NULL` kaydeder.
- `stok=0`, `ad_arama=Normalize(ad)` olarak kaydeder.

`Getir`: Ürün yoksa `MagazaHatasi("Ürün bulunamadı")` fırlatır.

- [ ] **Adım 4: Çalıştır, testlerin geçtiğini gör** — `dotnet test`. Beklenen: atlanan test hariç hepsi geçer.

- [ ] **Adım 5: Commit** — `git add -A; git commit -m "feat: ad ve barkod araması"`

---

### Task 3 (Görev 3): Satış, mal girişi, ürün düzenleme

**Dosyalar:**
- Değiştir: `src/Dukkan/Magaza.cs`
- Test: `tests/Dukkan.Tests/MagazaTests.cs`

**Arayüzler:**
- Üretir (`Magaza` üzerinde):
  - `long SatisYap(long urunId, long adet, long birimKurus)` → yeni stok
  - `long MalGirisi(long urunId, long adet, long? yeniFiyatKurus)` → yeni stok
  - `void Duzenle(long urunId, string? barkod, string ad, long satisKurus, long stok, bool pasif)`

Her metot tek bir SQLite transaction'ı içinde çalışır: stok güncellemesi ve hareket kaydı ya birlikte yazılır ya hiç yazılmaz.

- [ ] **Adım 1: Başarısız testleri yaz** (ve Görev 2'deki `Skip`'i kaldır)

```csharp
[Fact]
public void SatisYap_stoktan_duser_kayitli_fiyati_degistirmez()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 18000); m.MalGirisi(id, 5, null);
    Assert.Equal(3, m.SatisYap(id, 2, 15000));
    Assert.Equal(18000, m.Getir(id).SatisKurus);
}

[Fact]
public void SatisYap_stok_eksiye_dusebilir()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
    Assert.Equal(-1, m.SatisYap(id, 1, 100));
}

[Fact]
public void SatisYap_pasif_urunu_ve_gecersiz_adedi_reddeder()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
    Assert.Throws<MagazaHatasi>(() => m.SatisYap(id, 0, 100));
    Assert.Throws<MagazaHatasi>(() => m.SatisYap(id, 1, -5));
    m.Duzenle(id, "1", "A", 100, 0, pasif: true);
    Assert.Throws<MagazaHatasi>(() => m.SatisYap(id, 1, 100));
}

[Fact]
public void MalGirisi_stok_ekler_ve_istenirse_fiyati_gunceller()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
    Assert.Equal(12, m.MalGirisi(id, 12, 150));
    Assert.Equal(150, m.Getir(id).SatisKurus);
}

[Fact]
public void Duzenle_stok_degisirse_duzeltme_kaydi_olusur_degismezse_olusmaz()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
    m.Duzenle(id, "1", "B", 100, 0, false);
    Assert.Null(m.Son("urunler"));                       // Görev 4'te yazılır
    m.Duzenle(id, "1", "B", 100, 7, false);
    Assert.Equal("duzeltme", m.Son("urunler")!.Tur);
    Assert.Equal(7, m.Getir(id).Stok);
}
```

Not: Son test `Son` metodunu kullanıyor. Görev 3'te `[Fact(Skip="Görev 4")]` ile işaretle.

- [ ] **Adım 2: Çalıştır, başarısız olduğunu gör** — `dotnet test`

- [ ] **Adım 3: Kodu yaz**

Ortak doğrulamalar:
- `adet < 1` → `MagazaHatasi("Adet en az 1 olmalı")`
- Herhangi bir fiyat `< 0` → `MagazaHatasi("Fiyat eksi olamaz")`
- Ürün yok → `"Ürün bulunamadı"`

Metot başına davranış:
- `SatisYap`: Ürün pasifse `"Bu ürün pasif"` hatası. Değilse `tur='satis'` hareketi yazılır (`adet`, `birim_kurus`) ve `stok -= adet` yapılır.
- `MalGirisi`: Pasif kontrolü yok; aktifleştirme `Duzenle` ile yapılır. `tur='giris'` hareketi yazılır. `yeniFiyatKurus` mevcut fiyattan farklıysa `eski_fiyat_kurus` ve `yeni_fiyat_kurus` doldurulur ve fiyat güncellenir. Ardından `stok += adet`.
- `Duzenle`: Ad, barkod ve fiyat için `YeniUrun` doğrulamalarını uygular. Stok değiştiyse `tur='duzeltme'` hareketi yazılır (`eski_stok`, `yeni_stok`). `ad_arama` güncellenir.

`tarih` alanı `DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")` ile yazılır.

- [ ] **Adım 4: Çalıştır, geçtiğini gör** — `dotnet test`

- [ ] **Adım 5: Commit** — `git add -A; git commit -m "feat: satış, mal girişi ve ürün düzenleme"`

---

### Task 4 (Görev 4): Son işlem ve geri alma

**Dosyalar:**
- Değiştir: `src/Dukkan/Magaza.cs`
- Test: `tests/Dukkan.Tests/MagazaTests.cs`

**Arayüzler:**
- Üretir:
  - `record SonIslem(long HareketId, string Tur, string UrunAd, long? Adet, long? BirimKurus, long? EskiStok, long? YeniStok, string Tarih, bool Iptal);`
  - `SonIslem? Son(string sekme)`:
    - `sekme="satis"` → `tur='satis'`
    - `sekme="urunler"` → `tur IN ('giris','duzeltme')`
    - Başka bir değer → `MagazaHatasi`
  - `void GeriAl(long hareketId)`

**Kural:** Sadece kendi sekmesindeki en son hareket geri alınabilir, o da iptal edilmemişse. İptal edilmiş son kayıttan önceki kayıt geri alınamaz; zincirleme geri alma yok.

- [ ] **Adım 1: Başarısız testleri yaz** (ve Görev 3'teki `Skip`'i kaldır)

```csharp
[Fact]
public void GeriAl_satisi_iptal_eder_stoku_geri_verir()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100); m.MalGirisi(id, 5, null);
    m.SatisYap(id, 2, 100);
    m.GeriAl(m.Son("satis")!.HareketId);
    Assert.Equal(5, m.Getir(id).Stok);
    Assert.True(m.Son("satis")!.Iptal);
}

[Fact]
public void GeriAl_ayni_kaydi_ikinci_kez_ve_eski_kaydi_reddeder()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
    m.SatisYap(id, 1, 100); var ilk = m.Son("satis")!.HareketId;
    m.SatisYap(id, 1, 100); var son = m.Son("satis")!.HareketId;
    Assert.Throws<MagazaHatasi>(() => m.GeriAl(ilk));
    m.GeriAl(son);
    Assert.Throws<MagazaHatasi>(() => m.GeriAl(son));
    Assert.Throws<MagazaHatasi>(() => m.GeriAl(ilk));
}

[Fact]
public void GeriAl_duzeltme_araya_giren_satisi_korur()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100); m.MalGirisi(id, 10, null);
    m.Duzenle(id, "1", "A", 100, 5, false);   // 10 -> 5
    m.SatisYap(id, 2, 100);                   // 5 -> 3
    m.GeriAl(m.Son("urunler")!.HareketId);    // düzeltme (-5) geri: 3 + 5
    Assert.Equal(8, m.Getir(id).Stok);
}

[Fact]
public void GeriAl_fiyat_degistiren_girisi_fiyatla_birlikte_geri_alir()
{
    var m = Yeni(); var id = m.YeniUrun("1", "A", 100);
    m.MalGirisi(id, 4, 150);
    m.GeriAl(m.Son("urunler")!.HareketId);
    Assert.Equal((0L, 100L), (m.Getir(id).Stok, m.Getir(id).SatisKurus));
}
```

- [ ] **Adım 2: Çalıştır, başarısız olduğunu gör** — `dotnet test`

- [ ] **Adım 3: Kodu yaz**

`Son`: İlgili türlerdeki `ORDER BY id DESC LIMIT 1` kaydını, ürün adıyla birlikte döner.

`GeriAl`, tek transaction içinde:
1. Hareket ilgili sekmenin son kaydı değilse veya `iptal_tarih` doluysa `MagazaHatasi("Sadece son işlem geri alınabilir")` fırlatır.
2. Stoğu türe göre düzeltir:
   - satis → `stok += adet`
   - giris → `stok -= adet`; `eski_fiyat_kurus` doluysa fiyat bu değere döner
   - duzeltme → `stok -= (yeni_stok - eski_stok)`. Fark uygulanır, eski değere atanmaz; böylece araya giren satışlar korunur.
3. `iptal_tarih`'i doldurur.

- [ ] **Adım 4: Çalıştır, geçtiğini gör** — `dotnet test`

- [ ] **Adım 5: Commit** — `git add -A; git commit -m "feat: son işlemi geri alma"`

---

### Task 5 (Görev 5): API uçları ve pencere

**Dosyalar:**
- Oluştur: `src/Dukkan/Api.cs`, `src/Dukkan/AnaPencere.cs`, `src/Dukkan/index.html` (bu görevde sadece `<h1>Dükkan</h1>`)
- Değiştir: `src/Dukkan/Program.cs`

**Arayüzler:**
- Kullanır: Görev 2–4'teki `Magaza` metotları.
- Üretir: `static class Api { static void Esle(WebApplication app, Magaza m); }`

Uçlar (JSON camelCase; tüm `MagazaHatasi` → `400 {"hata": mesaj}`):

| Yöntem | Yol | Gövde / sorgu | Dönüş |
|---|---|---|---|
| GET | `/` | – | gömülü `index.html` (`text/html; charset=utf-8`) |
| GET | `/api/ara?q=` | – | `Urun[]` |
| GET | `/api/barkod?b=` | – | `Urun[]` (pasifler dahil) |
| GET | `/api/urun/{id}` | – | `Urun` |
| POST | `/api/urun` | `{barkod, ad, satisKurus}` | `{id}` |
| PUT | `/api/urun/{id}` | `{barkod, ad, satisKurus, stok, pasif}` | `204` |
| POST | `/api/satis` | `{urunId, adet, birimKurus}` | `{stok}` |
| POST | `/api/giris` | `{urunId, adet, yeniFiyatKurus}` | `{stok}` |
| GET | `/api/son?sekme=` | – | `SonIslem` veya `204` |
| POST | `/api/geri-al/{hareketId}` | – | `204` |

Barkod GET'te sorgu parametresi olarak gider, çünkü yazılı barkodlarda `/` gibi karakterler olabilir.

**Program.cs akışı (`[STAThread]`):**
1. `args[0]=="--aktar"` ise `Aktarim.Calistir(args)` çağır ve çık (Görev 7). Bu görevde dalı boş bırak.
2. `dukkan.db`'yi `AppContext.BaseDirectory` altında aç ve `SemaOlustur` çalıştır.
3. `WebApplication.CreateBuilder()` oluştur. Kestrel `127.0.0.1:0` dinler; loglama sadece uyarı ve üstü.
4. `Api.Esle` çağır, `app.StartAsync().GetAwaiter().GetResult()` ile başlat.
5. Adresi `IServerAddressesFeature`'dan al.
6. `Application.Run(new AnaPencere(adres))` çalıştır, pencere kapanınca `app.StopAsync()`.

**AnaPencere:**
- `Form`: başlık "Dükkan", ekranı kaplar (`Maximized`).
- `WebView2` kontrolü `Dock=Fill`.
- `Source = new Uri(adres)`.
- WebView2 Runtime bulunamazsa `MessageBox` ile "WebView2 bulunamadı" der ve kapanır.

- [ ] **Adım 1: Kodu yaz** (iş kuralı yok, sadece eşleme; testi Adım 2'deki duman testi)

- [ ] **Adım 2: Duman testi**

Çalıştır: `dotnet run --project src/Dukkan`
Beklenen: "Dükkan" başlıklı tam ekran pencere ve içinde "Dükkan" yazısı. Pencere kapanınca süreç sonlanır (`Get-Process Dukkan` boş döner).

- [ ] **Adım 3: Testlerin hâlâ geçtiğini gör** — `dotnet test`

- [ ] **Adım 4: Commit** — `git add -A; git commit -m "feat: API uçları ve WebView2 penceresi"`

---

### Task 6 (Görev 6): Arayüz — iki sekme

**Dosyalar:**
- Değiştir: `src/Dukkan/index.html`

**Arayüzler:**
- Kullanır: Görev 5'teki uçlar.
- Üretir (aynı dosyada, global): `function fiyatOku(metin) -> number|null` (kuruş) ve `function fiyatYaz(kurus) -> string` (`"180,00"`).

**Ekran:** Spec 5.2'deki iki taslak.
- Büyük yazı (taban 20px, ürün adı ve fiyat ~40px).
- Üstte iki büyük sekme düğmesi; açılışta Satış seçili.
- Her sekmede en üstte arama kutusu. Her işlemden ve sekme değişiminden sonra odak oraya döner.

**Arama davranışı (iki sekmede aynı, spec 5.3):**
- **Yazarken:** 250 ms bekledikten sonra `/api/ara` çağrılır ve en fazla 50 sonuç listelenir. Okla gezilir, Enter ile veya tıklayarak seçilir.
- **Enter basılınca:** Bekleyen ad araması iptal edilir ve `/api/barkod` çağrılır. Sonuca göre:
  - Tek aktif eşleşme varsa ürün açılır.
  - Birden fazla aktif eşleşme varsa liste gösterilir.
  - Hiç aktif eşleşme yok ama pasif eşleşme varsa:
    - Satış sekmesinde "Bu ürün pasif" uyarısı çıkar.
    - Ürünler sekmesinde `confirm("Bu ürün pasif, aktifleştirilsin mi?")` sorulur; evet ise `PUT /api/urun/{id}` ile `pasif=false` gönderilir ve ürün açılır.
  - Hiç eşleşme yoksa ad araması sonuçları gösterilir. O da boşsa:
    - Satış sekmesinde "Ürün bulunamadı".
    - Ürünler sekmesinde "Yeni ürün olarak ekle" düğmesi. Arama metni rakamlardan oluşuyorsa barkod alanına, değilse ad alanına önceden yazılır.

**Satış sekmesi:**
- Ad ve fiyat büyük gösterilir. Adet 1, fiyat ürün fiyatıyla dolu gelir.
- `stok <= 0` ise kırmızı "Stokta yok (stok: N) — satış yine de yapılabilir" uyarısı çıkar.
- "SATIŞ YAP" → `POST /api/satis`, ardından ekran temizlenir.

**Ürünler sekmesi:**
- "Gelen adet" ve "Yeni fiyat" (mevcut fiyatla dolu) alanları.
- "STOĞA EKLE" → `POST /api/giris`. `yeniFiyatKurus` alanı fiyat değiştiyse doldurulur, değişmediyse `null` gönderilir.
- "Düzenle" → ad, fiyat, stok, barkod, pasif alanlarını gösterir ve "Kaydet" → `PUT` yapar.
  - Barkod alanı odaktayken okuyucunun gönderdiği Enter formu kaydetmez.
  - Barkod değiştiyse kaydetmeden önce `/api/barkod` ile kontrol edilir. Başka bir üründe varsa `confirm("Bu barkod '<ad>' ürününde de var. Yine de kaydedilsin mi?")` sorulur (spec 5.5: uyar, engelleme).
- **Yeni ürün formu:** barkod, ad, fiyat, adet alanları. Kaydedilince önce `POST /api/urun`, sonra adet > 0 ise `POST /api/giris` çağrılır.

**Her iki sekmenin altı:**
- `/api/son` sonucu tek satır olarak gösterilir; iptal edilmişse üstü çizili olur.
- İptal edilmemişse yanında "Geri al" düğmesi bulunur. Düğme `confirm("Son işlem geri alınsın mı?")` sorar, onaylanırsa `POST /api/geri-al/{id}` çağrılır.
- Bu satır her işlemden sonra yenilenir.

**Hatalar:** API `400` dönerse `hata` metni ekranda kırmızı gösterilir. `alert` kullanılmaz; okuyucu Enter'ı alert'i kapatmak için yutar.

- [ ] **Adım 1: Fiyat okuma için kendi kendini kontrol eden test yaz**

`index.html` içinde, `?test` ile açılınca çalışan bir blok:

```js
if (location.search === '?test') {
  const t = [['180',18000],['180,5',18050],['180,50',18050],['180.50',18050],[' 7 ',700],
             ['abc',null],['',null],['-5',null],['1,234',null]];
  const hata = t.filter(([g,b]) => fiyatOku(g) !== b);
  document.title = hata.length ? 'TEST HATA ' + JSON.stringify(hata) : 'TEST TAMAM';
}
```

Kural: Tek bir `,` veya `.` ondalık ayıracıdır ve ondan sonra en fazla 2 hane gelir. Binlik ayıracı kabul edilmez; bu yüzden "1,234" geçersizdir. Eksi değer de geçersizdir.

- [ ] **Adım 2: Arayüzü yaz** (yukarıdaki davranışlar)

- [ ] **Adım 3: Fiyat testini çalıştır**

`AnaPencere` geçici olarak `adres + "/?test"` açacak şekilde değiştirilir, ya da sunucu çalışırken tarayıcıda `http://127.0.0.1:<port>/?test` açılır.
Beklenen: Sayfa başlığı `TEST TAMAM`. Geçici değişikliği geri al.

- [ ] **Adım 4: Elle kontrol** (`dotnet run --project src/Dukkan`)

Klavyeyle (barkod okuyucu gibi: hızlı yaz + Enter):
1. Ürünler sekmesinde bilinmeyen barkod `123` + Enter → "Yeni ürün olarak ekle" → ad "TEST ÜRÜN", fiyat "50", adet 3 → kaydedilir, stok 3 görünür.
2. Satış sekmesinde `123` + Enter → ürün açılır → fiyatı "40" yap → SATIŞ YAP → alttaki satırda "TEST ÜRÜN x1 40,00" görünür.
3. Satış sekmesinde "test ü" yaz → listede çıkar. Seçince fiyat 50,00 görünür; kayıtlı fiyat değişmemiştir.
4. "Geri al" → onayla → satır üstü çizili olur, stok 3'e döner.
5. Ürünler sekmesinde Düzenle → pasif işaretle → Kaydet. Satış sekmesinde `123` + Enter → "Bu ürün pasif".

- [ ] **Adım 5: Commit** — `git add -A; git commit -m "feat: satış ve ürünler sekmeleri"`

---

### Task 7 (Görev 7): Eski veriden aktarım

**Dosyalar:**
- Oluştur: `src/Dukkan/Aktarim.cs`, `aktarim/aktar.ps1`
- Değiştir: `src/Dukkan/Program.cs` (`--aktar` dalı)
- Test: `tests/Dukkan.Tests/AktarimTests.cs`

**Arayüzler:**
- Kullanır: `Db`, `Metin.Normalize`
- Üretir:
  - `static class Aktarim { static int Calistir(string[] args); static (string EskiKod, Urun Urun) SatirOku(string satir); static string Rapor(SqliteConnection c); }`
  - Kullanım: `Dukkan.exe --aktar <girdi.tsv> <hedef.db>` → çıkış kodu 0 = tamam, 1 = hata.

**TSV biçimi** (aktar.ps1 üretir, UTF-8, başlıksız, sekme ayraçlı). Sütunlar:
1. `mlz_kodu`
2. `barkod`
3. `mlz_tanim`
4. `satis_fiyat1` (decimal, nokta ondalık)
5. `alis_fiyat`
6. `mevcut_stok` (bigint)
7. `pasif_kodu` (int)

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
[Fact]
public void SatirOku_alanlari_esler_kurusa_cevirir()
{
    var (kod, u) = Aktarim.SatirOku("3564\t8699120035539\tROSE LEGEN 8NO\t180.00\t27.50\t18\t0");
    Assert.Equal(("3564", "8699120035539", "ROSE LEGEN 8NO", 18000L, 2750L, 18L, false),
                 (kod, u.Barkod, u.Ad, u.SatisKurus, u.AlisKurus, u.Stok, u.Pasif));
}

[Fact]
public void SatirOku_bos_barkod_null_absurt_stok_ve_pasif()
{
    var (_, u) = Aktarim.SatirOku("1\t\tKISKAÇLI TOKA\t0.00\t0.00\t-8699905590092\t1");
    Assert.Equal((null, -8699905590092L, true), (u.Barkod, u.Stok, u.Pasif));
}

[Fact]
public void SatirOku_sutun_sayisi_yanlissa_hata()
    => Assert.Throws<FormatException>(() => Aktarim.SatirOku("1\t2\t3"));

[Fact]
public void Calistir_hedef_dosya_varsa_dokunmadan_durur()
{
    var hedef = Path.GetTempFileName();             // var olan dosya
    File.WriteAllText(hedef, "canli");
    var tsv = Path.GetTempFileName();
    File.WriteAllText(tsv, "1\t1\tA\t1.00\t1.00\t1\t0\n");
    Assert.Equal(1, Aktarim.Calistir(["--aktar", tsv, hedef]));
    Assert.Equal("canli", File.ReadAllText(hedef));
}
```

Not: `SatirOku` içindeki `Urun` nesnesinin `Id` değeri 0'dır. `EskiKod`, `Calistir` içinde `eski_kod` sütununa yazılır.

- [ ] **Adım 2: Çalıştır, başarısız olduğunu gör** — `dotnet test`

- [ ] **Adım 3: Kodu yaz**

`SatirOku`:
- `\t` ile böler. Sütun sayısı 7 değilse `FormatException(satır)` fırlatır.
- Sayılar `CultureInfo.InvariantCulture` ile okunur. Kuruş hesabı: `(long)Math.Round(decimal * 100)`.
- Boş barkod `null` olur. `pasif_kodu != 0` ise pasif.

`Calistir`:
1. Argüman sayısını kontrol eder.
2. Hedef dosya varsa `"Hedef zaten var, silmeden önce yedekle: <yol>"` yazar ve `1` döner.
3. Yeni db'yi oluşturur ve `SemaOlustur` çalıştırır.
4. Tüm satırları tek bir transaction içinde ekler: `ad_arama=Normalize(ad)`, `eski_kod=mlz_kodu`. Hareket kaydı oluşmaz; aktarım başlangıç durumudur.
5. Herhangi bir satır hatalıysa transaction geri alınır, yarım kalmış hedef dosya silinir ve `1` döner.
6. Başarılıysa eklenen ürün sayısını ve `Rapor`'u yazar, `0` döner.

Konsol çıktısı için: `Program.Main` başında `--aktar` dalında `AttachConsole(-1)` (`kernel32` P/Invoke) çağrılır. Uygulama `WinExe` olduğu için bu olmadan çıktı terminale düşmez.

`Rapor`, üç liste:
- `ABS(stok) > 100000` olan ürünler
- `satis_kurus = 0` olan aktif ürünler
- Birden fazla üründe geçen barkodlar

Her satır: `eski_kod | barkod | ad | değer`.

`aktar.ps1` (parametreler: `-Mdf` varsayılan `eski-veri\AKILLI_PROGRAM.mdf`, `-Hedef` varsayılan `dukkan.db`):
1. `.mdf` ve `.ldf` dosyalarını `$env:TEMP\dukkan-aktarim-<tarih>\` altına kopyalar. Orijinale asla dokunulmaz.
2. `sqllocaldb start MSSQLLocalDB` çalıştırır ve kopyayı `DUKKAN_AKTARIM` adıyla attach eder. Aynı isimde açık bir veritabanı varsa önce detach eder.
3. `sqlcmd -f 65001 -h -1 -W -s "<TAB>"` ile şu sorguyu `urunler.tsv` dosyasına yazar:
   ```sql
   SET NOCOUNT ON;
   SELECT REPLACE(REPLACE(ISNULL(mlz_kodu,''),CHAR(9),' '),CHAR(10),' '),
          REPLACE(REPLACE(ISNULL(barkod,''),CHAR(9),' '),CHAR(10),' '),
          REPLACE(REPLACE(ISNULL(mlz_tanim,''),CHAR(9),' '),CHAR(10),' '),
          CAST(ISNULL(satis_fiyat1,0) AS decimal(18,2)),
          CAST(ISNULL(alis_fiyat,0) AS decimal(18,2)),
          CAST(ISNULL(mevcut_stok,0) AS bigint),
          ISNULL(pasif_kodu,0)
   FROM tbl_mlz_stok;
   ```
   Not: `sqlcmd -W` boş alanları da korur. TSV'de satır sayısı 5467 olmalı; script bunu yazdırır.
4. Veritabanını detach eder ve geçici kopyayı siler.
5. `dotnet run --project src/Dukkan -- --aktar <tsv> <Hedef>` çalıştırır ve çıkış kodunu döner.

- [ ] **Adım 4: Testlerin geçtiğini gör** — `dotnet test`

- [ ] **Adım 5: Gerçek veriyle çalıştır**

Çalıştır: `powershell -File aktarim/aktar.ps1 -Hedef $env:TEMP\dukkan-deneme.db`
Beklenen:
- "5467 ürün aktarıldı"
- Raporda en az 8 absürt stok, 9 civarı fiyatı 0 olan ürün ve `8699120035539` barkodu.

Kontrol: `dotnet run --project src/Dukkan` ile `dukkan-deneme.db` kullanılarak "rose" aranır ve sonuç bulunur. Bunun için deneme db'sini geçici olarak `src/Dukkan/bin/...` altına `dukkan.db` adıyla kopyala, sonra sil.

- [ ] **Adım 6: Commit** — `git add -A; git commit -m "feat: eski veriden ürün aktarımı"`

---

### Task 8 (Görev 8): Tek exe olarak yayınlama

**Dosyalar:**
- Oluştur: `yayinla.ps1`
- Değiştir: `.gitignore` (`yayin/` ekle)

- [ ] **Adım 1: `yayinla.ps1` yaz**

Tek satır: `dotnet publish src/Dukkan -c Release -o yayin`

- [ ] **Adım 2: Çalıştır ve kontrol et**

Beklenen:
- `yayin\Dukkan.exe` oluşur. Klasörde exe ve WebView2'nin gerektirdiği küçük dosyalar dışında `.dll` kalmaz.
- `yayin\Dukkan.exe`'ye çift tıklayınca pencere açılır ve exe'nin yanında `dukkan.db` oluşur.
- Pencere kapanınca süreç kalmaz.

WebView2 loader DLL'i single-file pakete girmezse `Dukkan.csproj`'a `<PublishSingleFile>` ile birlikte `IncludeAllContentForSelfExtract=true` ekle ve tekrar dene.

- [ ] **Adım 3: Testler son kez** — `dotnet test`. Beklenen: hepsi geçer.

- [ ] **Adım 4: Commit** — `git add -A; git commit -m "build: tek exe yayınlama"`

---

## Geçiş günü (kod değil, kullanıcı adımı — README'ye kopyalanır)

1. Eski programı kapat. Güncel `.mdf` ve `.ldf` dosyalarını `eski-veri\` altına kopyala.
2. Dükkan bilgisayarındaki deneme `dukkan.db` dosyasını sil. Bu adım, öncesindeki deneme satışlarını kasıtlı olarak siler.
3. `aktarim\aktar.ps1 -Hedef <yayin klasörü>\dukkan.db` çalıştır ve rapordaki ürünleri Düzenle ekranından düzelt.
