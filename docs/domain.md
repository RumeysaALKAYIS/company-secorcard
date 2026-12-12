# Domain

> Şirket Karnesi'nin ortak dili: iş, insanlar ve ajanlar aynı kelimeyi aynı anlamda kullanır.
> **Tek doğru kaynak:** `sirket-karnesi-domain-brief.pdf` (Alan Tanım Dokümanı v1.0, Aralık 2026,
> repo kökünde). Bu dosya onun bağlayıcı özetidir; ikisi çelişirse dur ve R-ramp'i kullan
> (`prompts/recovery/`), sessizce birini seçme.

## Ürün

Şirket Karnesi, 5–100 kişilik KOBİ'ler için sektör bağımsız, çok kiracılı bir SaaS yönetim
karnesidir. Excel (hedef/gider), e-posta (teklif) ve muhasebe programı arasında kopuk duran veriyi
tek zincirde birleştirir: **teklif → iş → gelir planı → tahsilat → hedef**.

- **Kurucu ilke:** hedef gerçekleşmesi elle girilmez, zincirden akar. Kullanıcıya çift veri girişi
  yaptıran her tasarım reddedilir.
- **Değildir:** CRM (iletişim geçmişi, aktivite, pazarlama yok) · muhasebe programı (fatura, KDV,
  resmi defter yok; entegrasyon v2).
- **v1 kapsamı:** 5 ekran (Karne, Teklif Hattı, İşler ve Gelir, Giderler, Hedefler), zincirin
  tamamı, Excel içe aktarım (müşteri, açık teklif, gider — zorunlu), 4 rol, haftalık e-posta özeti.
- **v1 kapsam dışı:** muhasebe entegrasyonu, çoklu para birimi, teklif PDF'i, aktivite/görev
  takibi, dış API.
- **v1 başarı kriterleri:** bir pilot şirket 4 hafta canlı — tekliflerin ≥%80'i sistemde, aylık
  kapanış ≤30 dk, GM karneyi haftada ≥2 kez açıyor, "hedefin neresindeyiz" Excel'siz cevaplanıyor.

**Personalar / roller:** Şirket Sahibi/GM (`sahip` — hedefleri koyar, karneyi okur) · Satış
Sorumlusu (`satış` — teklif hattı) · Finans/Operasyon (`finans` — gelir planı, tahsilat, gider) ·
Görüntüleyici (`görüntüleyici` — salt okunur).

## Ubiquitous language

Ekranda ve belgede Türkçe terim; kodda (sınıf, tablo, alan) İngilizce karşılık kullanılır.

| Term | Kod adı | Meaning | Notes / not to be confused with |
|---|---|---|---|
| Kurum | `Organization` | Kiracı; tüm verinin sahibi. Tek para birimi, mali yıl başlangıcı, gider kategorileri. | Müşteri değildir. |
| Kullanıcı | `User` | Bir kuruma bağlı kişi; rolü: sahip / satış / finans / görüntüleyici. | |
| Müşteri | `Customer` | Hafif kart: unvan, iletişim, etiketler. Teklif ve işlerin çapası. | CRM kaydı değil; iletişim geçmişi yok. |
| Teklif | `Quote` | `TKF-YYYY-NNN` kimlikli, sürümlü teklif. | Revizyon ayrı teklif değildir. |
| Revizyon | `QuoteRevision` | Teklifin sürümü (R0, R1, …): tutar, kapsam notu, tarih. Salt ekleme. | Son sürüm = geçerli tutar. |
| Teklif Hattı | Pipeline | Açık (sonuçlanmamış) tekliflerin toplamı ve listesi. | |
| Kazanma oranı | Win rate | Sonuçlanan tekliflerde KAZANILDI oranı (adet ve tutar bazında). | Kayıp neden kodlarından beslenir. |
| İş (sözleşme) | `Job` | `İŞ-NNN` kimlikli sözleşme; kazanılan tekliften ya da doğrudan açılır. | Teklif değildir; tutarı sözleşme tutarıdır. |
| Dağıtım şablonu | Allocation template | Sözleşme tutarının aylara dağılım kuralı: tek seferlik / N eşit taksit / aylık tekrarlı (bitişli veya süresiz) / elle. | |
| Gelir Planı Satırı | `RevenueLine` | İşin bir döneme düşen planlı tutarı. Durum: BEKLİYOR → TAHSİL EDİLDİ. | GECİKTİ saklanan bir durum değildir (D6). |
| Tahsilat | Collection | Bir satırın TAHSİL EDİLDİ işaretlenmesi (tarih + isteğe bağlı not). | Fatura değildir. |
| Geciken tahsilat | Overdue collection | BEKLİYOR + dönemi geçmiş satır. | Hesaplanır. |
| Gider | `Expense` | Tarih, kategori (kurum tanımlı), tutar, açıklama, isteğe bağlı tekrar kuralı. | |
| Hedef | `Target` | Dönem (ay) × metrik. v1 metriği: tahsil edilen gelir. | Çeyrek/yıl = ay toplamı (roll-up). |
| Gerçekleşme | Actual | Dönemde tahsil edilen gelir (nakit esası). | Elle girilmez (D1). |
| Dönem | `Period` | `YYYY-MM` biçiminde ay. | |
| Karne | Scorecard | Hesaplanan görünüm: hedef vs gerçekleşme, açık hat, gelir−gider, geciken tahsilat, ileri projeksiyon. | Varlık değildir; tablo tutulmaz (D7). |
| Projeksiyon | Projection | Planlı satırlar + tekrarlı giderlerin gelecek aylara yansıması. | Ufuk: 12 ay kayan (D16). |
| Olay kaydı | `EventLog` | Durum geçişi, revizyon, hedef değişikliği; aktör ve zaman. Salt ekleme. | |

**Teklif durumları:** TASLAK → GÖNDERİLDİ ⇄ REVİZYONDA → KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ.
**Kayıp neden kodları:** fiyat / rakip / zamanlama / diğer. **İş durumları:** AKTİF → TAMAMLANDI | İPTAL.

## Business rules

- **D1** — Gerçekleşme elle girilmez; yalnızca tahsilattan (TAHSİL EDİLDİ satırlardan) hesaplanır.
- **D2** — Teklif kimliği `TKF-YYYY-NNN`, iş kimliği `İŞ-NNN`; sayaçlar kurum bazındadır.
- **D3** — Teklif revizyonları salt eklemedir (R0, R1, …); eski sürüm silinmez ve değiştirilmez.
  Teklifin geçerli tutarı son sürümün tutarıdır.
- **D4** — Teklif yalnızca şu geçişleri yapar: TASLAK→GÖNDERİLDİ, GÖNDERİLDİ⇄REVİZYONDA,
  GÖNDERİLDİ→KAZANILDI|KAYBEDİLDİ|VAZGEÇİLDİ. KAYBEDİLDİ neden kodu zorunludur. Sonuçlanmış teklif
  tekrar açılmaz.
- **D5** — Kazanılan teklif bir işe dönüşür; sözleşme tutarı son revizyonun tutarıdır. Teklifsiz
  (doğrudan) iş de açılabilir.
- **D6** — GECİKTİ saklanmaz: BEKLİYOR durumunda ve dönemi bugünden (kurum saat dilimiyle) önce
  olan satır GECİKTİ olarak hesaplanır.
- **D7** — Karne toplamları ayrı tabloda tutulmaz; her seferinde sorgu/görünümle hesaplanır.
- **D8** — Bir işin gelir planı satırlarının toplamı, işin sözleşme tutarına tam olarak eşittir
  (elle düzenlemede de). N eşit taksitte yuvarlama farkı son taksite eklenir.
- **D9** — Hedefler aylık girilir; çeyrek ve yıl hedefi ay hedeflerinin toplamıdır. Elle çeyrek
  hedefi girilebilir; toplamla farkı uyarıyla gösterilir. Her hedef değişikliği tarihçeye yazılır
  (kim, ne zaman, eski değer).
- **D10** — EventLog salt eklemedir: durum geçişleri, revizyonlar ve hedef değişiklikleri aktör ve
  zamanla kaydedilir.
- **D11** — Tutarlar KDV hariç yönetim rakamlarıdır; kurumun tek para birimi vardır.
- **D12** — Bir kurumun verisi başka bir kuruma hiçbir yoldan görünmez ve yazılamaz.
- **D13** — Görüntüleyici rolü hiçbir veriyi değiştiremez.
- **D14** — Gerçekleşme **nakit esasıyla** hesaplanır: gerçekleşme dönemi = tahsilat tarihinin
  dönemi. Tahakkuk esası v1'de yoktur.
- **D15** — Kısmi tahsilatta satır ikiye bölünür: tahsil edilen kısım TAHSİL EDİLDİ, kalan kısım
  aynı dönemde BEKLİYOR. Toplam değişmez (D8 korunur).
- **D16** — Projeksiyon ufku 12 ay kayan pencere: süresiz aylık sözleşmeler bugünden 12 ay ileriye
  satır üretir ve ay geçtikçe uzar; bitişli işler sözleşme sonuna kadar satır üretir.
- **D17** — Geçmiş ay kayıtları kilitlenmez (v1); her düzeltme EventLog'a yazılır.
- **D18** — Tekrarlı gider gelecek aylara projeksiyon üretir; ay içinde öneri olarak gelir, tek
  tıkla onaylanınca gider kaydı olur.

## Key domain invariants

- Gerçekleşme hiçbir ekrandan veya API'den elle yazılamaz (D1).
- Bir işin plan satırları toplamı ≠ sözleşme tutarı olan bir durum kalıcı hale gelemez (D8).
- Revizyon, EventLog ve hedef tarihçesi kayıtları güncellenmez ve silinmez (D3, D9, D10).
- Hiçbir sorgu, kiracı filtresi olmadan kiracı verisi döndürmez (D12).

## Sensitive areas

- **Kurum izolasyonu** (D12) — bir hata başka şirketin finansal verisini sızdırır.
- **Para hesapları** (D1, D6, D8, D9, D14, D15, D16, karne toplamları) — yanlış sayı yanlış
  yönetim kararı demektir.
- **Değiştirilemez kayıtlar** (D3, D9 tarihçesi, D10) — denetim izinin güvenilirliği.
- **Kimlik ve yetki** (roller, D13, `docs/security.md`) — yetki matrisi bir izin listesidir.

Hassas alana dokunan spec'te clarify kapısı lite'ta da sorulur; her kapı insanda kalır
(`Approvals: auto` uygulanmaz — bu projede triyaj için istisna: `docs/process.md` P2); yalnız
belge değiştirmeyen her düzeltme turu yeniden review edilir; her kriter bir bilinçli kırmayla
kırmızıya döndürülür.

## Open questions (deferred)

Fiyatlama, ek hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) ve KDV dahil (brüt)
gösterim tercihi bootstrap'ta ertelendi → `specs/backlog.md`.
