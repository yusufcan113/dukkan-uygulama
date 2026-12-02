# Ürün ekle düğmesi + düğme ikonları — tasarım önerisi

Tarih: 2026-12-02 · Durum: **ONAYLANDI 2026-12-02** — kullanıcı: A yolu, önerilerin hepsi uygun (eski düğme kalır, "+" kalır, eşleme olduğu gibi). Küçük iş (tek dosya): plan yazılmadan yönetici doğrudan uyguladı.
Dosya: `src/Dukkan/index.html` (tek dosya, exe'ye gömülü). Yeni paket yok, C# değişmez.

## 1. "+ Yeni ürün" düğmesi

**Ne için:** Kullanıcı ekranda ürün ekleme düğmesini bulamadı. Bugün "Yeni ürün olarak ekle" yalnız ÜRÜNLER'de arama/okutmadan sonra çıkıyor (`mod = 'yok'`, index.html:345, :384).

**Kullanıcı kararı (kesin, 2026-12-02):** düğme yalnız ÜRÜNLER sekmesinde, BORÇ'taki "+ Yeni müşteri" (`bYeniAc`, index.html:569/577) gibi: sekme açılınca hep görünür, basınca form açılır. Mevcut `mod = 'yeni'` formu yeniden kullanılır.

**Tasarım (tek yaklaşım, karar verildiği için seçenek yok):**
- Yer: ÜRÜNLER'de zaten yalnız orada görünen `#raporSatir` satırı var (index.html:62, gösterimi :208). Düğme bu satıra, "Satış raporu"nun yanına girer:
  `<button class="orta" id="yeniUrunAc">+ Yeni ürün</button>` — `.orta` sınıfı, "+ Yeni müşteri" ile aynı görünüm. Görünürlük için ek kod yok: satır zaten `s !== 'urunler'` iken gizli.
- Davranış: `temizle(); yeniOnDeger = { barkod: '', ad: '' }; mod = 'yeni'; ciz();` — `temizle` önce açık ürünü/listeyi kapatır, böylece Vazgeç (`vazgec`, :495) boş ekrana döner, eski ürüne değil. `ciz` + `odak` barkod kutusuna odaklar (:153), okuyucuyla barkod okutulabilir.
- Kaydet: değişmez, mevcut `yeniKaydet` (:540): ürün oluşur, Adet > 0 ise ilk stok girişi yapılır, ürün kartı açılır.
- Aramadan sonra çıkan "Yeni ürün olarak ekle" düğmesi **kalır** (aranan barkodu/adı forma hazır doldurduğu için yararlı). Bkz. Soru 2.
- Satış sekmesinde ve BORÇ'ta görünmez (müşteri görmesin, karar böyle).

**Kabul ölçütü (öneri, kullanıcı onaylayacak):** ÜRÜNLER'e geçince ekranın üstünde "+ Yeni ürün" hep görünür; basınca barkod/ad/fiyat/alış/adet formu açılır, imleç barkodda; kaydedince ürün kartı açılır ve stok girilen adet olur. SATIŞ ve BORÇ'ta bu düğme yoktur.

**Elle kontrol:** ÜRÜNLER → + Yeni ürün → barkod okut → ad/fiyat/adet → Kaydet → SATIŞ'ta okut, sepete gelsin. Vazgeç/Esc boş ekrana dönsün. Var olan barkodla kaydetmede sunucu hatası ekranda görünsün.

## 2. Sekme ve düğmelere küçük ikonlar

**Ne için:** Güzel görünsün, okuması zor olan bir bakışta düğmeyi tanısın.

**Kapsam:** SATIŞ, ÜRÜNLER, BORÇ (sekmeler); SATIŞI BİTİR, VERESİYE, SATIŞI İPTAL, FİŞ YAZDIR, STOĞA EKLE, Düzenle (ürün ve borç), + Yeni müşteri, + Yeni ürün, Satış raporu. Diğer küçük düğmeler (Kaydet, Vazgeç, x, Geri…) kapsam dışı.

### Yaklaşımlar

| | Nasıl | Artısı | Eksisi |
|---|---|---|---|
| **A. CSS maske (önerilen)** | `<style>`'a tek blok: `.ikon` düğmelerine `::before` ile 1em'lik kutu, `background: currentColor`, `mask: url("data:image/svg+xml,…")`. Her düğme kendi `id`'siyle seçilir (`#t-satis::before{…}`). | HTML ve JS şablonlarına dokunulmaz; JS her çizimde düğmeyi yeniden yaratsa da ikon CSS'ten gelir. Renk düğmenin yazı rengini izler (yeşil üstüne beyaz, mavi çerçevede mavi, seçili sekmede beyaz). Tek yerde, kolay silinir. | data-URI SVG'ler CSS'te biraz okunaksız; her ikon bir satır. |
| B. Satır içi SVG `<symbol>` + `<use>` | `<body>` başına gizli `<svg>` içinde 13 `<symbol>`; her düğmenin metnine `<svg class="ik"><use href="#i-satis"/></svg>` eklenir. | SVG'ler okunaklı, klasik yöntem. | 13 yerde HTML/şablon değişir (5'i JS şablonunda); daha çok satır, şablon hatası riski. |
| C. Emoji (🛒 📦 📒 ✅ 🖨️) | Metnin başına emoji. | Neredeyse sıfır kod. | Windows'ta renkli, düğme rengine uymaz, "oyuncak" görünür; bazıları (📒) anlam taşımaz. Güzel görünsün isteğine ters. |

**Öneri: A.** İstenen görünümü (sade, düğme rengine uyan çizgi ikonlar) en az değişiklikle verir; mevcut JS'e hiç dokunmadığı için satış/veresiye akışını bozma riski yok. İkon çizimleri: Lucide tarzı, 24×24, 2px çizgi (kendimiz çiziyoruz, lisans/paket yok).

### İkon eşlemesi (öneri)

| Düğme (id) | İkon |
|---|---|
| SATIŞ `#t-satis` | alışveriş arabası |
| ÜRÜNLER `#t-urunler` | kutu/paket |
| BORÇ `#t-borc` | defter |
| SATIŞI BİTİR `#satisBitir` | onay işareti (✓) |
| VERESİYE `#veresiye` | kişi + saat (sonra ödenecek) |
| SATIŞI İPTAL `#satisIptal` | çarpı (✕) |
| FİŞ YAZDIR `#fisYazdir` | yazıcı |
| STOĞA EKLE `#stogaEkle` | kutu + artı |
| Düzenle `#duzenle`, `#bDuzenleAc` | kalem |
| + Yeni müşteri `#bYeniAc` | kişi + artı (metindeki "+" kalır mı: Soru 3) |
| + Yeni ürün `#yeniUrunAc` | kutu + artı |
| Satış raporu `#raporDugme` | çubuk grafik |

Boyut: 1.1em, metinle arası 0.4em, `vertical-align` ortalı. Sekmelerde (26px yazı) ~29px, küçük düğmelerde ~22px.

**Kabul ölçütü (öneri):** Listedeki her düğmede yazının solunda, düğmenin yazı rengiyle aynı renkte küçük bir resim görünür; seçili sekmede beyazlaşır; düğmelerin yeri/boyu ve tıklama davranışı değişmez.

**Önizleme:** `preview-ikonlar.html` (bu oturumun scratchpad klasöründe; yol kullanıcıya iletildi). Tarayıcıda açılınca önce/sonra yan yana görünür.

## Kapsam dışı / riskler
- Yeni barkodla kaydedilen ürünün aynı barkodu var mı kontrolü sunucuda (mevcut davranış), değişmiyor.
- A yolunda `mask` desteği: WebView2 (Chromium) tam destekler; başka tarayıcı hedefi yok.
- Test: index.html için otomatik test yok; doğrulama elle kontrolle (C# testleri etkilenmez, yine de `dotnet test` koşulur).

## Kullanıcıya sorular (en önemli ilk)
1. **İkon yolu A (CSS maske, çizgi ikonlar) olsun mu?** Önizlemeye bakıp B ya da emoji (C) tercih ederseniz söyleyin.
2. Aramadan sonra çıkan "Yeni ürün olarak ekle" düğmesi kalsın mı? (Öneri: kalsın; aranan barkodu forma hazır yazıyor.)
3. "+ Yeni müşteri" / "+ Yeni ürün" yazısındaki "+" ikonla birlikte kalsın mı, yoksa ikon yeter mi? (Öneri: "+" kalsın, iki düğme aynı görünsün.)
4. İkon eşlemesinde değiştirmek istediğiniz var mı (ör. VERESİYE için kişi+saat yerine defter)?
