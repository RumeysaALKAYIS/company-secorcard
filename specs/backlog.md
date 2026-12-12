# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`; in this project also `Deferred by: agent (ADR-0002)`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Fiyatlama modeli (kurum başı sabit mi, kullanıcı başı mı) — Source: bootstrap 2026-12-06
  (PDF §9) — Severity: low (satış kararı, koda etkisi yok) — Recommendation: pilot öncesi satış
  kararı; faturalama gerekirse spec — Deferred by: Rumeysa Alkayisn, 2026-12-06, v1 kodunu etkilemiyor
- **B-2** — Ek hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) — Source: bootstrap 2026-12-06
  (PDF §9) — Severity: low — Recommendation: pilot geri bildirimiyle v2 spec'i — Deferred by:
  Rumeysa Alkayisn, 2026-12-06, PDF v1'i yalnız gelir metriğiyle sınırlıyor
- **B-3** — KDV dahil (brüt) gösterim tercihi parametresi — Source: bootstrap 2026-12-06 (PDF §9) —
  Severity: low — Recommendation: pilot geri bildirimiyle karar; v1 KDV hariç (D11) — Deferred by:
  Rumeysa Alkayisn, 2026-12-06, v1 kapsamı dışında
- **B-4** — PostgreSQL Row Level Security ile kiracı izolasyonuna ikinci savunma hattı — Source:
  bootstrap 2026-12-06 — Severity: medium — Recommendation: v2'de RLS politikası + bağlantı başına
  `app.org_id`; v1'de EF global filter + mimari/entegrasyon testleri — Deferred by: Rumeysa Alkayisn,
  2026-12-06, v1 ölçeğinde filtre + testler yeterli
- **B-5** — KVKK süreçleri (aydınlatma metni, kişisel veri silme talebi) — Source: bootstrap
  2026-12-06 — Severity: medium — Recommendation: pilot canlıya geçmeden önce ürün/hukuk kararı +
  spec — Deferred by: Rumeysa Alkayisn, 2026-12-06, ürün kararı
- **B-6** — Kullanılmayan ikinci faktör kodu (`AuthenticatorManager` e-posta/OTP), içindeki İngilizce
  kullanıcı metinleri ve yalnız onun için gelen MailKit bağımlılığı — Source: review 1 I-2, spec 0001,
  2026-12-06 — Severity: low — Recommendation: ikinci faktör spec'i gelince Türkçeleştir ve
  sınırla; gelmezse kodu ve MailKit'i kaldır — Deferred by: agent (ADR-0002), 2026-12-06, ikinci
  faktörü ayarlayan uç nokta yok, bu dilimde ölü kod
- **B-7** — Kilitli girişte `Retry-After` / `lockedUntil` erken çıkabiliyor (en eski kayıt, birazdan
  silinecek reddedilmiş bir deneme olabilir) — Source: review 2 N-3, spec 0001, 2026-12-06 —
  Severity: low — Recommendation: kilit bitişini yalnız değerlendirilmiş denemelerden hesapla
  (kayda "beklemede/başarısız" işareti) — Deferred by: agent (ADR-0002), 2026-12-06, güvenlik sınırı
  (pencere başına ≤5 değerlendirme) korunuyor, yalnız kullanıcı deneyimi
- **B-8** — Oturum kenar durumları (frontend): (a) çıkışta 401 sonrası yenileme ağ hatasıyla
  düşerse oturum yalnız yerelde biter, çerez kalabilir — yenileme sonucu üç durumlu olmalı;
  (b) bilinçli çıkıştan hemen sonra bekleyen bir istek "Oturumunuzun süresi doldu" gösterebiliyor;
  (c) "Tekrar dene" sonrası odak `<body>`'ye düşüyor; (d) yeni access token'ı sekmeler arasında
  BroadcastChannel ile paylaşmak (her sekme sırayla kendi rotasyonunu yapıyor) — Source: review 1–3
  düzeltme turları (L-3, L-4, M-2, review 3 I-2), spec 0001, 2026-12-06 — Severity: low —
  Recommendation: oturum yönetimine dokunan sonraki spec'te birlikte ele al — Deferred by: agent
  (ADR-0002), 2026-12-06, 2 düzeltme turundan sonra açık kalan low kenar durumlar
- **B-9** — Backend artıkları: (a) `LoginCommand` hâlâ `_userRepository.UpdateAsync(user)` ile tam
  satır yazıyor (Known trap: `UpdateAsync` eşzamanlı yazımı ezer); (b) `LoginAttempts` tüm e-posta
  budaması `AttemptedAt` üzerinde indekssiz tarıyor; (c) eski dev veritabanlarında soft-delete
  edilmiş refresh token satırları kalıyor — Source: review 1–2 düzeltme turları, spec 0001,
  2026-12-06 — Severity: low — Recommendation: (a) kullanıcı güncellemelerini koşullu/alan bazlı
  yap, (b) `AttemptedAt` indeksi migration'ı, (c) tek seferlik temizlik — Deferred by: agent
  (ADR-0002), 2026-12-06, bugünkü ölçekte etkisiz
- **B-10** — Test güvenilirliği: (a) refresh yarışı testi
  (`ReuseRacingADescendantRefresh_LeavesNoUsableToken`) eski kodda olasılıklı kırmızı — iki
  sıralamayı sahte repository ile deterministik dayatan bir Application birim testi eklenmeli;
  (b) `TestDatabase.DisposeAsync` bir kez başarısız olup veritabanı bıraktı (neden kaydedilmedi;
  1 saatlik temizlik yakalıyor) — Source: review 3 I-3, review 2 düzeltme turu, spec 0001,
  2026-12-06 — Severity: low — Recommendation: deterministik birim testi; dispose hatasını loglayıp
  sınıflandır — Deferred by: agent (ADR-0002), 2026-12-06, mevcut testler yeşil ve davranış kod
  gerekçesiyle güvence altında
- **B-11** — Arayüz yazı tipi Inter (mockup) değil, sistem yazı tipi — Source: VERIFY 1 V-8, spec 0001,
  2026-12-06 — Severity: low — Recommendation: Inter'i kendi sunucumuzdan sun (`@fontsource/inter`,
  OFL-1.1 — yeni paket, insan onayı); Google Fonts'tan yükleme KVKK ve CSP açısından önerilmez —
  Deferred by: agent (ADR-0002), 2026-12-06, yeni bağımlılık insan onayı ister; spec piksel
  birebirliğini bağlayıcı saymaz
- **B-12** — Kullanıcı ve rol yönetimi ekranı: sahip kurumuna kullanıcı ekler, rol atar (sahip /
  satış / finans / görüntüleyici); rollerin yetkileri kodda sabit kalır (`docs/security.md` izin
  listesi) — Source: spec 0002 PLAN, R-10 görüşmesi, 2026-12-12 — Severity: medium (pilot için
  gerekli: bugün kullanıcılar yalnız demo verisiyle oluşur) — Recommendation: matristeki
  "Kullanıcı ve kurum ayarları" satırı için ayrı bir spec; 0002 Hedefler'den sonra, pilottan önce.
  Yetkileri ekrandan düzenleme (izin listesini çalışma anına taşımak) önerilmedi — Deferred by:
  Rumeysa Alkayisn, 2026-12-12, ayrı spec olarak sıraya alındı
