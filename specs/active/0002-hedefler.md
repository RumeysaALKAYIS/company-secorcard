# Spec 0002 — Hedefler: aylık hedef girişi, tarihçe ve Karne'de çeyrek hedefi

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done
- Supersedes: 0001/AC-7 — yan menüde "Hedefler" artık "yakında" değil, Hedefler ekranına giden
  bağlantıdır; Teklif Hattı, İşler ve Gelir, Giderler "yakında" kalır (R-10 kararı, Rumeysa Alkayisn,
  2026-12-12)

## Intent
Şirket sahibi (GM), mali yılın her ayı için tahsil edilen gelir hedefini Hedefler ekranında girer;
çeyrek ve yıl hedefi ay hedeflerinin toplamı olarak görünür (D9). İsterse bir çeyreğe elle hedef de
koyar; ay toplamıyla farkı uyarıyla gösterilir. Her hedef değişikliği kimin, ne zaman, eski ve yeni
değerle değiştirdiğini gösteren silinmez bir tarihçeye yazılır — "hedefi küçültüp tutturma" görünür
olur (D9, D10). Başarı: GM yılın hedeflerini tek ekranda girer ve Karne'deki "çeyrek hedefi" kartı
ilk kez gerçek bir sayı gösterir. Bilerek yapılmayan: gerçekleşme hesabı (tahsilat özelliğiyle
gelir, D1), hedef/gerçekleşme grafiği, geçen yılın gerçekleşmesi sütunu, gelir dışı hedef
metrikleri (B-2), Excel'den hedef aktarımı.

## Requirements
- **R1 — Hedefleri görme.** Kurumun her kullanıcısı Hedefler ekranında seçili mali yılın 12 ayını
  (kurumun mali yıl başlangıcına göre sıralı, dört çeyreğe gruplu) ve her ayın hedefini görür.
  Seçilebilen mali yıllar: önceki, içinde bulunulan (kurum saat dilimine göre bugün) ve sonraki.
  Ekran açıldığında içinde bulunulan mali yıl seçilidir.
- **R2 — Toplamlar (D9).** Her çeyreğin ay toplamı o çeyreğin girilmiş ay hedeflerinin toplamıdır;
  yıl toplamı yılın girilmiş ay hedeflerinin toplamıdır. Hiç ay hedefi girilmemiş çeyrek ya da yıl
  için toplam "hedef yok" olarak görünür. Elle çeyrek hedefi yıl toplamını değiştirmez.
- **R3 — Hedef girme ve değiştirme.** Yalnız `sahip` rolündeki kullanıcı ay hedeflerini ve elle
  çeyrek hedeflerini girer, değiştirir veya kaldırır. Değişiklikler ekranda toplanır ve tek
  "Kaydet" ile birlikte kaydedilir: ya hepsi kaydedilir ya hiçbiri. Geçmiş aylar da düzenlenebilir
  (v1'de kilit yoktur, D17).
- **R4 — Değer kuralları.** Hedef tam sayı tutardır (kuruşsuz, KDV hariç, kurumun para birimiyle;
  D11), 0 ile 999.999.999.999 arasındadır. Giriş bin ayracıyla ("4.500.000") ya da ayraçsız
  ("4500000") yazılabilir. 0 geçerli bir hedeftir; alanı boşaltmak o dönemin hedefini kaldırır.
  Kurala uymayan bir değer varsa hiçbir değişiklik kaydedilmez ve alanın yanında neden
  gösterilir. Baştaki "₺" işareti ile baştaki ve sondaki boşluklar yok sayılır ("₺1.500.000" kabul);
  bin ayracı yalnız üçlü gruplar arasında olabilir ("1.50.000" reddedilir).
- **R5 — Elle çeyrek hedefi (D9).** Sahip bir çeyreğe elle hedef girebilir. Elle hedef varsa o
  çeyreğin geçerli hedefi odur; yoksa geçerli hedef ay toplamıdır. Elle hedef ile ay toplamı
  farklıysa (ve o çeyrekte en az bir ay hedefi varsa) fark, yönüyle birlikte uyarı olarak
  gösterilir. Elle hedefi kaldırmak geçerli hedefi yeniden ay toplamı yapar.
- **R6 — Değişiklik tarihçesi (D9, D10).** Kaydedilen her değişiklik, değişen her dönem için bir
  tarihçe kaydı üretir: dönem (ay ya da elle çeyrek), eski değer (yoksa "hedef yok"), yeni değer
  (kaldırıldıysa "hedef yok"), değiştiren kişi ve zaman (kurum saat dilimiyle). Değeri değişmeyen
  dönem kayıt üretmez. Tarihçe kayıtları hiçbir yoldan değiştirilemez ve silinemez. Her kullanıcı
  seçili mali yılın tarihçesini en yeni kayıt üstte görür. Zaman dakikaya kadar gösterilir
  ("09.12.2026 14:32"); aynı kayıtta değişen dönemler aynı zamanı taşır.
- **R7 — Eşzamanlı değişiklik.** Bir kullanıcı ekranı açtıktan sonra aynı mali yılın hedefleri
  başka biri tarafından kaydedilmişse, onun kaydı reddedilir; önceki kaydedilenin değerleri
  korunur ve kullanıcıya ekranı yenilemesi söylenir. Hiçbir değişiklik sessizce ezilmez.
- **R8 — Karne'de çeyrek hedefi.** Karne'deki çeyrek kartı içinde bulunulan mali çeyreğin geçerli
  hedefini (R5) gösterir. Gerçekleşme bu dilimde "—" kalır (tahsilat yok, D1). Geçerli hedef
  yoksa kart "Henüz hedef girilmedi" der; sahip için Hedefler ekranına bir bağlantı vardır. Elle
  hedef ile ay toplamı arasındaki fark uyarısı kartta da görünür.
- **R9 — Yetki ve izolasyon.** Satış, finans ve görüntüleyici Hedefler ekranını ve tarihçeyi salt
  okunur görür; hedef değiştirme girişimleri her yoldan reddedilir ve hiçbir şey değişmez (D13,
  `docs/security.md` "Hedef koy/değiştir": yalnız sahip). Bir kurumun hedefleri ve tarihçesi başka
  bir kuruma hiçbir yoldan görünmez ve yazılamaz (D12).

## User experience
- **Flow:** Yan menü → "Hedefler" (artık "yakında" değil) → seçili mali yılın tablosu →
  (sahip) ay ya da elle çeyrek alanına tutar yazar → "Kaydet" → "Hedefler kaydedildi" →
  tarihçede yeni kayıtlar. "Vazgeç" kaydedilmemiş değişiklikleri geri alır. Kaydedilmemiş
  değişiklik varken başka sayfaya geçmek ya da mali yılı değiştirmek onay ister. Sekmeyi kapatma ya da yenilemede
  tarayıcının kendi uyarısı çıkar. Karne'de çeyrek
  kartı → (sahip, hedef yoksa) "Hedef gir" bağlantısı → Hedefler.
- **States:**
  - Hedefler: yükleniyor (iskelet tablo) · yüklenemedi ("Hedefler yüklenemedi", korelasyon kodu,
    "Tekrar dene") · boş yıl (alanlar boş, "Bu mali yıl için henüz hedef girilmedi") · dolu ·
    kaydedilmemiş değişiklik var (değişen alanlar işaretli, "Kaydet" etkin; değişiklik yokken
    "Kaydet" pasif) · kaydediliyor ("Kaydediliyor…", düğmeler pasif) · kaydedildi ("Hedefler
    kaydedildi" durum mesajı) · doğrulama hatası (alan altında neden, hata özeti) · çakışma
    ("Hedefler siz düzenlerken başka biri tarafından değiştirildi. Değişikliklerinizi kaydetmek
    için sayfayı yenileyin." — girilen değerler ekranda kalır) · kaydetme hatası (genel mesaj +
    korelasyon kodu, girilen değerler kaybolmaz) · salt okunur (satış/finans/görüntüleyici:
    tutarlar metin olarak, "Kaydet" yok, "Hedefleri yalnız Sahip değiştirebilir." bilgisi) ·
    elle çeyrek farkı uyarısı ("Elle girilen çeyrek hedefi ay toplamından ₺300.000 fazla.").
  - Tarihçe (Hedefler'in yan paneli): kayıt yok ("Henüz değişiklik yok") · kayıtlar.
  - Karne çeyrek kartı: hedef var ("₺4.800.000 → —", "Gerçekleşme tahsilatlar işlendikçe
    görünür") · hedef yok ("—", "Henüz hedef girilmedi", sahip için "Hedef gir") · fark uyarısı.
  - Telefon (≤ 640 px): sayfa yatay kaymaz; tablo kendi kutusunda kayabilir; yan panel tablonun
    altına iner.
- **Design reference:** Claude artifact mockup, sürüm `1797017625-a533` (2026-12-11):
  https://claude.ai/artifact/X9MtbZz5is3hAUF9SP4veG — artboard'lar: "Hedefler" (Tweaks: durum —
  dolu / değişiklik / kaydediliyor / kaydedildi / doğrulama / çakışma / kaydetme hatası / boş yıl;
  rol — sahip / salt okunur), "Hedefler — yükleniyor / yüklenemedi / ayrılma onayı", "Karne —
  çeyrek hedef kartı" (Tweaks: elle + fark / ay toplamı / hedef yok sahip / hedef yok salt
  okunur). Telefon görünümü ayrı artboard değildir: sayfalar akışkandır, dar genişlikte yan panel
  tablonun altına iner. Bilgi mimarisi bağlayıcıdır, piksel birebirliği değil (`docs/process.md`
  P1).
- **Accessibility:** her tutar alanının ekran okuyucuya okunan etiketi vardır ("Ocak 2026
  hedefi", "2026 Q4 elle çeyrek hedefi"); Tab sırası mali yıl seçici → aylar dönem sırasıyla
  (çeyreğin elle hedefi kendi ayından sonra) → Vazgeç → Kaydet; doğrulama hatası alana bağlıdır
  ve özet `role="alert"` ile duyurulur; "Hedefler kaydedildi" ve yükleniyor `role="status"`;
  metin kontrastı ≥ 4.5:1; dokunma hedefleri ≥ 44 px.

## Constraints & out of scope
- **Sensitive area: Para hesapları** (D9 toplamları, Karne çeyrek hedefi) — `docs/domain.md`.
- **Sensitive area: Değiştirilemez kayıtlar** (D9 tarihçesi, D10) — `docs/domain.md`.
- **Sensitive area: Kimlik ve yetki** (yalnız sahip yazar, D13) ve **Kurum izolasyonu** (D12).
- **Önkoşul: spec 0003** (`Targets.Write` yalnız sahipte) yayınlanmış olmalı — rol → yetki
  eşlemesi hassas bir izin listesidir ve öğe eklemek kendi mini-spec'ini ister (`docs/testing.md`,
  Lists that grow; R-10 kararı, Rumeysa Alkayisn, 2026-12-12). Okuma, mevcut `Scorecard.Read` ile
  yapılır ("Karne ve tüm listeleri okuma"); yeni okuma yetkisi eklenmez.
- Ölçek: kurum başına mali yıl başına en çok 12 ay + 4 çeyrek hedefi; tarihçe sayfalamasız
  gösterilir (seçili mali yılın tüm kayıtları).
- **Out of scope:** gerçekleşme ve tahsilat (0003 sonrası); geçen yılın gerçekleşmesi sütunu
  (tahsilatla gelir); hedef/gerçekleşme grafiği; gelir dışı metrikler (B-2); hedef kopyalama /
  "geçen yıldan aktar"; Excel içe aktarım; mali yıl başlangıcını ya da para birimini değiştirme
  (kurum ayarları ekranı yok); ay kapanışı kilidi (D17); e-posta özeti.
- **Split:** önerilen bölme — (a) aylık hedef + tarihçe + yetki/izolasyon/eşzamanlılık, (b) elle
  çeyrek hedefi + Karne kartı (AC-7, AC-8); bir arada tutuldu — Rumeysa Alkayisn, 2026-12-11: tek
  kullanıcı yeteneği (hedef koymak); (b) tek başına çok küçük ve bölünürse 0002 Karne'de görünür
  bir değişiklik üretmez.

## Acceptance criteria
- [ ] AC-1 — Demo Kurum A'nın sahibi (Ocak başlangıçlı mali yıl, sabit saat 2026-12-11) yan
  menüden Hedefler'i açınca "2026 mali yılı" seçili gelir; Ocak 2026 … Aralık 2026 dört çeyrek
  altında sırayla listelenir; tutarlar `tr-TR` biçimindedir ("₺1.500.000"). Mali yılı Nisan'da
  başlayan bir kurumda aynı gün "2026 mali yılı" Nisan 2026 … Mart 2027'dir ve Q1 = Nisan–Haziran.
- [ ] AC-2 — Mali yıl seçicide yalnız önceki, içinde bulunulan ve sonraki mali yıl vardır; seçim
  değişince o yılın hedefleri ve tarihçesi görünür.
- [ ] AC-3 — Sahip Ekim, Kasım ve Aralık 2026'ya 1.500.000 girip kaydedince "Hedefler kaydedildi"
  görünür; ekran yeniden yüklendiğinde aynı değerler gelir; Q4 ay toplamı ₺4.500.000, yıl toplamı
  girilmiş tüm ayların toplamıdır; hiç ay hedefi olmayan çeyreğin toplamı "hedef yok" görünür.
- [ ] AC-4 — 0 ve 999.999.999.999 kabul edilir; "4.500.000" ile "4500000" aynı hedefi kaydeder.
  -1, 1.000.000.000.000, "12,5" ve "abc" reddedilir: alanın altında neden yazar ve aynı kayıtta
  girilen geçerli değerler dahil hiçbir değişiklik kaydedilmez. Alanı boşaltıp kaydetmek o ayın
  hedefini kaldırır; 0 kaydedilen ay "₺0" gösterir ve toplama 0 olarak girer. " ₺1.500.000 "
  1.500.000 olarak kabul edilir; "1.50.000" reddedilir.
- [ ] AC-5 — Bir kayıtta Kasım 1.500.000 → 1.200.000 ve Aralık (yok) → 1.500.000 yapılınca
  tarihçeye tam iki kayıt eklenir: dönem, eski değer ("hedef yok" dahil), yeni değer, değiştiren
  kişinin adı ve kurum saat dilimiyle dakikaya kadar tarih-saat ("11.12.2026 15:04"); değeri değişmeyen aylar kayıt üretmez; en yeni
  kayıt en üsttedir; satış, finans ve görüntüleyici aynı tarihçeyi görür.
- [ ] AC-6 — Aynı ay üç kez değiştirilince tarihçede o ay için üç kayıt, doğru eski→yeni zinciriyle
  sırayla durur. Tarihçe kaydını değiştiren ya da silen hiçbir ekran veya API yolu yoktur; bunu
  bir test kanıtlar (değiştirme/silme denemesi reddedilir ya da yol bulunmaz).
- [ ] AC-7 — Sahip Q4'e elle 4.800.000 girip kaydedince (ay toplamı 4.500.000) Q4 satırında
  "Elle girilen çeyrek hedefi ay toplamından ₺300.000 fazla." uyarısı görünür; elle hedef ay
  toplamına eşitse uyarı yoktur; ay toplamı yoksa uyarı yoktur; elle hedefi boşaltıp kaydedince
  geçerli hedef yeniden ay toplamıdır. Elle hedef yıl toplamını değiştirmez ve tarihçeye
  "2026 Q4 (elle)" dönemiyle yazılır.
- [ ] AC-8 — Karne çeyrek kartı (sabit saat 2026-12-11, 2026 Q4): elle hedef 4.800.000 iken
  "₺4.800.000 → —" ve fark uyarısını; elle hedef yokken ay toplamı ₺4.500.000'ü; Q4'te hiç hedef
  yokken "—" ve "Henüz hedef girilmedi"yi gösterir. "Hedef gir" bağlantısı yalnız sahibe görünür
  ve Hedefler'i açar.
- [ ] AC-9 — Satış, finans ve görüntüleyici Hedefler'de tutarları metin olarak görür; giriş alanı ve
  "Kaydet" yoktur, "Hedefleri yalnız Sahip değiştirebilir." yazar. Bu rollerin doğrudan hedef
  değiştirme isteği 403 alır ve ne hedef ne tarihçe değişir.
- [ ] AC-10 — Demo Kurum A'nın hedefleri ve tarihçesi Demo Kurum B'nin hiçbir kullanıcısına hiçbir
  yoldan görünmez; Kurum B sahibinin hedef kaydı yalnız Kurum B'yi değiştirir, Kurum A'nın
  değerleri ve tarihçesi aynı kalır (D12).
- [ ] AC-11 — İki sahip oturumu 2026 mali yılını açar; ilki Aralık'ı kaydeder; ikincinin (eski
  ekrandan) kaydı reddedilir ve çakışma mesajı görünür, girdiği değerler ekranda kalır; ilkinin
  değerleri ve tarihçesi değişmez. Aynı anda gönderilen iki kayıttan en çok biri kabul edilir.
- [ ] AC-12 — Ekran durumları: yükleniyor (`role="status"`, iskelet); yüklenemedi (mesaj,
  korelasyon kodu, "Tekrar dene" yeniden yükler); boş yıl ("Bu mali yıl için henüz hedef
  girilmedi", tarihçe "Henüz değişiklik yok"); değişiklik yokken "Kaydet" pasif; kaydediliyor
  (düğmeler pasif, "Kaydediliyor…"); sunucu hatasında genel mesaj + korelasyon kodu ve girilen
  değerler kaybolmaz.
- [ ] AC-13 — Kaydedilmemiş değişiklik varken "Vazgeç" kaydedilmiş değerlere döner; başka menü
  öğesine geçmek ya da mali yılı değiştirmek onay sorar — onaylanmazsa ekran ve değerler kalır;
  sekmeyi kapatma/yenileme tarayıcının ayrılma uyarısını tetikler.
- [ ] AC-14 — Erişilebilirlik ve telefon: her tutar alanının erişilebilir adı dönemi söyler; Tab
  sırası UX'teki gibidir; doğrulama hata özeti duyurulur; axe-core (WCAG 2.1 AA) Hedefler'in
  durumlarında ve Karne kartında 0 ihlal; 44 px altı dokunma hedefi yok; 390 px genişlikte sayfa
  yatay kaymaz.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
