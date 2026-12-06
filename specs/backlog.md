# Backlog — deferred findings

Findings a human triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name>, <YYYY-MM-DD>, <why>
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
