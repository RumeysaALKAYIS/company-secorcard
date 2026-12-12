# Spec 0003 — Hedef yazma yetkisi: `Targets.Write` yalnız sahipte (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0003-plan.md`
- Self-critique: done
- Source: spec 0002 PLAN, R-10 kararı — rol → yetki eşlemesine öğe eklemek kendi mini-spec'ini
  ister (`docs/testing.md`, Lists that grow) — Rumeysa Alkayisn, 2026-12-12
- Design: none — no user interface
- Supersedes: none — yayınlanmış hiçbir kabul kriteri rol → yetki listelerini sabitlemez (0001'de
  bu listeyi `RoleOperationClaimsTests` birim testi sabitler; kriter eşlemesi yoktur)

## Intent
`docs/security.md` matrisindeki "Hedef koy/değiştir: yalnız sahip" satırı koda yansır: yeni
`Targets.Write` yetkisi yalnız sahip rolüne verilir. Bu, Hedefler'in (spec 0002) yazma yetkisinin
önkoşuludur; tek başına kullanıcıya görünür bir değişiklik yoktur. Hedefleri okumak mevcut
`Scorecard.Read` ("Karne ve tüm listeleri okuma") ile olur; yeni okuma yetkisi eklenmez.

## Changed behavior
- [ ] CB-1 — Sahip rolüyle giriş yapan kullanıcının erişim anahtarı (access token) `Targets.Write`
  yetkisini taşır; sahibin yetki listesi birebir `Customers.Read`, `Customers.Write`,
  `Scorecard.Read`, `Targets.Write`'tır.
- [ ] CB-2 — `docs/security.md` "Rol → operation claim eşlemesi" tablosunda `Targets.Write` satırı
  vardır (sahip ✔; satış, finans, görüntüleyici —) ve "Hedef koy/değiştir" matris satırına eşlenir.

## Preserved behavior
- [ ] PB-1 — Satış, finans ve görüntüleyicinin yetki listeleri birebir bugünkü gibidir (satış ve
  finans: `Customers.Read`, `Customers.Write`, `Scorecard.Read`; görüntüleyici: `Customers.Read`,
  `Scorecard.Read`); erişim anahtarlarında `Targets.Write` yoktur; görüntüleyici hiçbir yazma
  yetkisi taşımaz (D13).
- [ ] PB-2 — Mevcut uçların yetki davranışı aynıdır: görüntüleyici müşteri ekleyemez (403, kayıt
  oluşmaz — 0001/AC-11), her rol Karne özetini okur, oturumsuz istek 401 alır (0001/AC-6).

## Out of scope
- Hedef uçları, ekranı ve Karne kartı (spec 0002).
- Ayrı bir `Targets.Read` yetkisi (okuma `Scorecard.Read` ile).
- Kullanıcı ve rol yönetimi ekranı (B-12).
- **Sensitive area: Kimlik ve yetki** (`docs/domain.md`, `docs/security.md`) — izin listesine öğe
  ekleniyor.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
