# Spec 0001 — Walking skeleton: giriş, kurum izolasyonu ve boş Karne kabuğu

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent
Şirket Karnesi'nin uçtan uca çalışan ilk ve en küçük dilimi. Bir kurum kullanıcısı e-posta ve
parolasıyla giriş yapar ve kendi kurumunun (henüz boş) Karne ekranını görür; arka planda bir
kurumun verisinin başka bir kuruma görünmediği (D12) ilk günden kanıtlanır. Başarı: sonraki her
özellik bu iskeletin üzerine yalnızca kendi davranışını ekleyebilir — derleme, testler, mimari
kurallar, kiracı izolasyonu, giriş ve `./scripts/check` (fast + full, CI dahil) hazır ve yeşildir.
Bilerek yapılmayan: karnede gerçek sayılar; teklif, iş, gelir, gider, hedef özellikleri; kayıt
olma ekranı; Google/Microsoft girişi; parola sıfırlama; Excel içe aktarım; e-posta özeti.

## Requirements
- **R1 — Giriş.** Kayıtlı bir kullanıcı e-posta ve parolasıyla giriş yapar; giriş sonrası kendi
  kurumunun Karne ekranına ulaşır.
- **R2 — Hatalı giriş.** E-posta kayıtlı değilse de parola yanlışsa da kullanıcı aynı genel mesajı
  görür ("E-posta veya parola hatalı."); hangisinin yanlış olduğu belli edilmez.
- **R3 — Deneme sınırı.** Aynı e-posta için 15 dakika içinde 5 başarısız denemeden sonra o e-posta
  ile giriş, ilk başarısız denemeden 15 dakika geçene kadar reddedilir — parola doğru olsa bile —
  ve kullanıcı bunu söyleyen bir mesaj görür. Sınır kayıtlı olmayan e-postalara da aynen uygulanır
  (kayıtlı olup olmadığı belli edilmez); başarılı giriş sayacı sıfırlar. E-posta büyük/küçük harf
  duyarsızdır ve baş/son boşlukları kırpılır (karşılaştırma kültürden bağımsız, T1).
- **R4 — Oturum.** Oturum, kullanıcı fark etmeden yenilenir; kullanıcı etkin olduğu sürece tekrar
  giriş istenmez. Yenilenemeyen (süresi dolmuş, iptal edilmiş) oturumda kullanıcı giriş ekranına
  "Oturumunuzun süresi doldu" mesajıyla döner. Yenileme anahtarı 7 gün geçerlidir ve her
  kullanımda yenisiyle değiştirilir; daha önce kullanılmış bir anahtar tekrar gelirse o anahtardan
  türeyen tüm oturumlar iptal edilir. Kullanıcı birden fazla cihazda oturum açabilir. Oturumu olan
  kullanıcı Giriş ekranına gelirse Karne'ye yönlendirilir.
- **R5 — Çıkış.** Kullanıcı çıkış yapabilir; çıkıştan sonra aynı tarayıcıda Karne'ye tekrar
  giriş yapmadan ulaşılamaz ve çıkış öncesi oturum bilgisi bir daha kullanılamaz. Çıkış yalnızca
  o anki oturumu kapatır; diğer cihazlardaki oturumlar sürer.
- **R6 — Korumalı ekran.** Giriş yapmamış biri Karne'ye doğrudan gitmek istediğinde giriş ekranına
  yönlendirilir.
- **R7 — Karne kabuğu.** Karne ekranı brief'in bilgi mimarisini taşır: yan menüde 5 öğe (Karne
  etkin; Teklif Hattı, İşler ve Gelir, Giderler, Hedefler "yakında" etiketli ve tıklanamaz), üst
  çubukta dönem (ör. "2026 Q4"; çeyrek, kurumun mali yıl başlangıcına göre hesaplanır — demo
  kurumlarda Ocak), kullanıcı adı, rolü ve kurum adı, çıkış düğmesi; dört kahraman
  kart (Q4 hedefi → gerçekleşen, açık teklif hattı, bu ay gelir − gider, geciken tahsilat) ve
  "Aylık hedef vs gerçekleşme — son 6 ay" alanı — hepsi boş durumda. Karne, kurumun karne
  özetini sunucudan ister; bu dilimde özet boş değerler döndürür (yükleniyor ve hata durumları
  gerçek bir isteğe bağlıdır).
- **R8 — Kurum izolasyonu (D12).** Bir kurumun müşteri kayıtları başka bir kurumun kullanıcısı
  tarafından listelenemez, okunamaz, değiştirilemez, silinemez; başka kurumun kaydı istendiğinde
  "bulunamadı" cevabı alınır. İstekte başka bir kurum belirtilse bile kayıt, isteyen kullanıcının
  kurumuna yazılır. (Bu dilimde müşteri yalnızca API üzerinden eklenir ve listelenir; ekranı yok.)
- **R9 — Salt okunur rol (D13).** Görüntüleyici rolündeki kullanıcı müşteri ekleyemez.
- **R10 — Parola saklama (ADR-0001).** Parolalar ADR-0001'deki yöntemle saklanır; hiçbir yerde
  düz metin veya tek turluk özet olarak bulunmaz.
- **R11 — Demo verisi.** Yalnızca geliştirme ortamında, iki demo kurum oluşur: "Demo Kurum A"
  (bir `sahip`, bir `görüntüleyici`) ve "Demo Kurum B" (bir `sahip`). Üretim ortamında demo verisi
  oluşmaz.
- **R12 — Doğrulama sözleşmesi.** `./scripts/check` hem fast hem full profilde gerçek adımlarla
  çalışır ve yeşildir; CI'da full profil yeşildir; çalıştırma arkasında süreç ve veri bırakmaz.

## User experience
- **Flow:** Uygulama adresi → (oturum yoksa) Giriş ekranı → e-posta + parola → "Giriş yap" →
  Karne (boş). Karne'de "Çıkış" → Giriş ekranı. Oturum yenilenemezse → Giriş ekranı, "oturum
  doldu" mesajıyla.
- **States:**
  - Giriş: normal · gönderiliyor (düğme pasif, "Giriş yapılıyor…") · hatalı giriş (genel mesaj)
    · kilitli (15 dk mesajı, düğme pasif) · oturum doldu (bilgi mesajı).
  - Karne: yükleniyor (iskelet kartlar) · başarılı-boş (dört kart "—" ve boş metinleri, grafik
    alanında "Karne henüz boş") · hata ("Karne yüklenemedi", korelasyon kodu, "Tekrar dene") ·
    yetki yok → bu dilimde her rol Karne'yi görür; oturumsuz erişim yetki yok sayılır ve Giriş'e
    yönlendirir (R6).
  - Telefon (genişlik ≤ 640 px): menü bir menü düğmesinin arkasına geçer, kartlar alt alta dizilir,
    yatay kaydırma olmaz.
- **Design reference:** Claude artifact mockup, sürüm `1796555831-7c45` (2026-12-06):
  https://claude.ai/artifact/6rfYwnFkZEMSppskbjyZP3 — artboard'lar: "Karne — boş durum", "Giriş"
  (Tweaks: 5 durum), "Karne — yükleniyor / hata", "Karne — telefon". Bilgi mimarisi bağlayıcıdır,
  piksel birebirliği değil (`docs/process.md` P1).
- **Accessibility:** tüm akış klavyeyle yapılabilir (Tab sırası: e-posta → parola → Giriş yap;
  Karne'de menü → Çıkış); form alanlarının görünür etiketleri var; hata/kilit mesajları ekran
  okuyucuya duyurulur (`role="alert"`), yükleniyor durumu `role="status"`; metin kontrastı
  ≥ 4.5:1; dokunma hedefleri ≥ 44 px; "yakında" öğeleri tıklanamaz ve öyle duyurulur.

## Constraints & out of scope
- **Sensitive area: Kurum izolasyonu** (D12) — `docs/domain.md`.
- **Sensitive area: Kimlik ve yetki** (giriş, oturum, parola saklama, D13) — `docs/domain.md`,
  `docs/security.md`, ADR-0001.
- Yığın ve sürümler `docs/conventions.md`; katmanlar ve yasaklar `docs/architecture.md`.
- Karne'nin < 2 sn hedefi bu dilimde ölçülmez (gerçek sorgu yok).
- **Out of scope:** karnede gerçek sayılar ve grafik; teklif/iş/gelir/gider/hedef; müşteri ekranı;
  kayıt olma, e-posta doğrulama, parola sıfırlama/değiştirme; Google/Microsoft girişi; kullanıcı
  ve kurum yönetimi ekranı; Excel içe aktarım; e-posta özeti; arka plan işleri; PostgreSQL RLS
  (B-4); çok dilli arayüz (yalnız Türkçe).
- **Split:** önerilen bölme — (a) araç zinciri + kurum izolasyonu (UI'sız), (b) giriş/oturum +
  Karne kabuğu; bir arada tutuldu — Rumeysa Alkayisn, 2026-12-06: walking skeleton tanımı
  gereği uçtan uca tek dilimdir; (a) tek başına kullanıcıya görünür bir şey üretmez.

## Acceptance criteria
- [x] AC-1 — Demo Kurum A'nın `sahip` kullanıcısı doğru e-posta/parolayla giriş yapınca Karne
  ekranını görür; üst çubukta kendi adı, rolü ("Sahip"), "Demo Kurum A" ve kurumun mali yılına
  göre o anki çeyrek (sabit saat 2026-12-06 ve Ocak başlangıcıyla "2026 Q4") yazar.
- [x] AC-2 — Kayıtlı olmayan e-posta ile ve kayıtlı e-posta + yanlış parola ile yapılan iki giriş
  denemesi kullanıcıya birebir aynı mesajı ("E-posta veya parola hatalı.") ve aynı yanıt kodunu
  döndürür.
- [x] AC-3 — Aynı e-posta için 15 dk içinde 5. başarısız denemeden sonra doğru parolayla yapılan
  giriş de reddedilir ve kilit mesajı görünür; ilk başarısız denemeden 15 dk sonra (sabit saatle)
  doğru parolayla giriş başarılı olur. Başka bir e-postanın girişi bu kilitten etkilenmez; kayıtlı
  olmayan bir e-posta 5 denemeden sonra aynı kilit mesajını alır; "AYSE@…" ile "ayse@…" aynı
  hesaptır ve aynı sayacı paylaşır.
- [x] AC-4 — Kısa ömürlü oturum anahtarının süresi dolduğunda kullanıcı bir sonraki işlemde giriş
  ekranı görmeden devam eder (sessiz yenileme); yenileme anahtarı geçersiz veya süresi dolmuşsa
  Giriş ekranı "Oturumunuzun süresi doldu" mesajıyla açılır. Kullanılmış bir yenileme anahtarı
  tekrar gönderildiğinde reddedilir ve o oturum zincirinin tüm anahtarları geçersiz olur; 7 günü
  geçmiş anahtar reddedilir.
- [x] AC-5 — Çıkış yapıldıktan sonra Karne'ye gitmek Giriş ekranına yönlendirir ve çıkıştan önceki
  yenileme anahtarıyla yeni oturum alınamaz; aynı kullanıcının başka bir cihazdaki oturumu sürer.
  Oturumu olan kullanıcı Giriş ekranına gidince Karne'ye yönlendirilir. Yenileme anahtarı tarayıcıda betiklerin okuyamayacağı
  biçimde (httpOnly, Secure, SameSite=Strict) tutulur.
- [x] AC-6 — Oturumu olmayan biri Karne adresine doğrudan gittiğinde Giriş ekranına yönlendirilir;
  API'nin korumalı uçlarına oturumsuz istek 401 alır.
- [x] AC-7 — Karne başarılı-boş durumu: dört kahraman kart başlıklarıyla, "—" değeriyle ve
  mockup'taki boş metinleriyle; grafik alanı "Karne henüz boş" mesajıyla; yan menüde Karne etkin,
  diğer 4 öğe "yakında" etiketli ve tıklanamaz.
- [x] AC-8 — Karne yükleniyor durumunda iskelet kartlar ve ekran okuyucu için "Karne yükleniyor"
  gösterilir; sunucu hatasında "Karne yüklenemedi", bir korelasyon kodu ve "Tekrar dene" düğmesi
  görünür; "Tekrar dene" isteği yeniden yapar. Hata yanıtında stack trace, SQL veya iç tip adı yoktur.
- [x] AC-9 — Ekran genişliği 640 px ve altında menü bir menü düğmesinin arkasındadır (düğme
  açar/kapar), kartlar tek sütundadır, yatay kaydırma yoktur.
- [x] AC-10 — Kurum A kullanıcısının eklediği müşteriler Kurum B kullanıcısının listesinde yoktur;
  B, A'nın bir müşterisini kimliğiyle okumak, güncellemek veya silmek istediğinde 404 alır; B'nin
  isteğinde A'nın kurum kimliği gönderilse bile müşteri B'nin kurumuna yazılır.
- [x] AC-11 — Demo Kurum A'nın `görüntüleyici` kullanıcısı müşteri eklemek istediğinde 403 alır ve
  kayıt oluşmaz; aynı kullanıcı müşteri listesini okuyabilir.
- [x] AC-12 — Saklanan parola kaydı ADR-0001'deki biçimdedir (PBKDF2-HMAC-SHA512, ≥100.000
  iterasyon); veritabanında parola düz metin olarak veya tek turluk özet olarak bulunmaz.
- [x] AC-13 — Geliştirme ortamında uygulama ilk açılışta iki demo kurumu ve üç kullanıcıyı oluşturur
  (tekrar açılışta çoğaltmaz); üretim ortamı ayarıyla açılışta hiçbir demo kaydı oluşmaz.
- [x] AC-14 — `docs/architecture.md` "Forbidden dependencies" maddelerinin her biri bir mimari
  testle doğrulanır ve testler geçer; kurala aykırı bir bağımlılık eklendiğinde ilgili test kırmızıya
  döner (bilinçli kırma ile kanıtlanır).
- [x] AC-15 — `./scripts/check` ve `./scripts/check --fast` bu makinede gerçek adımlarla yeşildir;
  her test adımı sıfırdan fazla test çalıştırır; residue testi her iki profilde temizdir; CI'da
  full profil ve `doctor --strict` yeşildir.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 |
| Fix rounds | 6 (review 3 + VERIFY 2 + CI 1) |
| Review findings: real / noise / deferred | 16 / 3 / 5 (VERIFY+CI ayrıca: 8 / 0 / 1) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 (henüz üretimde değil) |
