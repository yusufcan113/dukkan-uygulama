# Müşteri borç (veresiye) defteri — tasarım

Tarih: 2026-12-02. Ana tasarımın ve `2026-12-02-sepet-bekletme-gunluk-toplam-design.md`'nin ekidir.

## Neden

Dükkanda veresiye veriliyor ve borçlar kâğıt defterde tutuluyor. Kimin ne kadar borcu olduğunu, ne aldığını, ne zamandır ödemediğini programdan görmek isteniyor. Eski defterdeki borçlar da programa geçirilecek.

## Hedefler

1. Yeni **BORÇ** sekmesi: müşteri listesi (ad soyad, telefon, borç, kaç gündür duruyor), üstte toplam alacak.
2. Liste **borcun ne zamandır durduğuna** göre sıralanır (en eski en üstte) — kullanıcı kararı. Borcu 0 olanlar en altta.
3. Müşteri detayı: hangi ürünü ne zaman aldığı (tarih, ürün, adet, tutar), ödemeler, açılış borcu, toplam borç.
4. Satış ekranında **VERESİYE** düğmesi: müşteri seçilir, sepet o müşterinin borcuna yazılır, stok normal satıştaki gibi düşer.
5. **Ödeme al**: tutar girilir, borçtan düşer.
6. **Açılış borcu**: eski defterden borç elle girilir (tutar, tarih, açıklama) — kullanıcı kararı.

## Hedef olmayanlar

- Ekstre/yazdırma, SMS/WhatsApp hatırlatma.
- Satış raporunda veresiye ile peşin satışın ayrılması (veresiye satış ciroya ve kâra satış anında girer).
- Normal satış akışında herhangi bir değişiklik.

## Anti-hedef

Satış ekranının karmaşıklaşması / normal satışın uzaması (kullanıcı: "satış kısmı komplike olacaksa istemiyorum"). Veresiye normal satışa yalnız bir düğme + müşteri seçimi ekler.

## Yaklaşımlar

- **A — Yalnız veresiye düğmesi:** Stok ve rapor doğru, ama eski defter girilemez.
- **B — Yalnız elle borç:** Stok düşmez, satış iki kez girilir.
- **C — İkisi (seçilen):** Satışta veresiye düğmesi + borç sekmesinde açılış borcu. Kullanıcı seçti; eski defter var.

## Tasarım

### Veri

- Yeni tablo `musteri(id, ad, ad_arama, telefon NULL, olusturma)`. `ad_arama` ürün aramasındaki `Metin.Normalize` ile.
- `hareket` tablosuna `musteri_id INTEGER NULL` sütunu (Db.cs'deki sütun ekleme döngüsüyle). Veresiye fişinin bütün satırları bu müşteriyi taşır; normal satışta NULL.
- Yeni tablo `borc(id, tarih, musteri_id, tur CHECK IN ('acilis','odeme'), tutar_kurus > 0, aciklama NULL, iptal_tarih NULL)`.
- Borç = iptal edilmemiş veresiye satış satırlarının toplamı + açılışlar − ödemeler. Saklanmaz, her seferinde hesaplanır.

### "Ne zamandır duruyor"

Ödemeler en eski borçtan (veresiye fişi veya açılış) başlayarak düşülür. Tam kapanmamış en eski kalemin tarihi "borç tarihi"dir; listede "N gündür" yazar. Borç 0 ise boş.

### Satış ekranı

Sepet düğmeleri: `[SATIŞI İPTAL] [VERESİYE] [SATIŞI BİTİR]`. VERESİYE açınca bir müşteri kutusu açılır: ad veya telefonla arama, sonuçlarda ad, telefon ve mevcut borç; tıklayınca fiş o müşteriye kaydedilir (`/api/fis`'e `musteriId`). "+ Yeni müşteri" ile ad (zorunlu) ve telefon girilip aynı anda kaydedilir. Vazgeç/Esc kutuyu kapatır, sepet olduğu gibi kalır. Sonrası normal BİTİR'le aynı (sepet kapanır, bekleyen müşteriye geçilir).

### BORÇ sekmesi

- Üst: arama kutusu (ad/telefon), "Toplam alacak: X TL", "+ Yeni müşteri".
- Liste: Ad soyad · telefon · borç · N gündür.
- Müşteriye tıklayınca detay: hareketler tarih sırasıyla (veresiye fişleri ürün satırlarıyla, açılış ve ödemeler), toplam borç. Düğmeler: **Ödeme al**, **Açılış borcu ekle**, **Düzenle** (ad/telefon).

### Yanlış girişleri düzeltme

- Veresiye fişi: mevcut "geri al" son satış için çalışmaya devam eder; iptal edilen fiş borçtan düşer.
- Ödeme / açılış: detayda her satırda **İptal** düğmesi (onay sorulur), `iptal_tarih` yazılır, silinmez.

## Kurucunun kararları (benim önerim, değiştirilebilir)

- Telefon isteğe bağlı; ad zorunlu. Aynı ad iki kez girilebilir (telefon ayırır).
- Borçtan fazla ödeme reddedilir ("Borç X TL, fazla ödeme alınamaz").
- Açılış borcunun tarihi varsayılan bugün, değiştirilebilir (defterdeki tarih girilsin, "kaç gündür" doğru çıksın).
- Müşteri silinmez; borcu 0 olan müşteri listenin en altında kalır.
- Ödeme alındıktan sonra veresiye fişi geri alınırsa borç eksiye düşebilir; engellenmez, eksi borç olduğu gibi gösterilir (nadir durum).
- Veresiye satış satış raporunda ciroya girer (ödeme ciroya girmez, çift sayılmaz).
