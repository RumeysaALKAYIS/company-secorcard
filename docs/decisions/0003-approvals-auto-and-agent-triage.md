# ADR 0003 — Approvals: auto ile devredilmiş triyajın birlikte çalışması

- Status: Accepted
- Date: 2026-12-12

## Context
ANEW v2.0.0 (ANEW-0013) `**Approvals: auto**` kuralını getirdi: spec onayından sonra plan onayı
(bağımsız plan kontrolüyle) ve triyaj (reviewer'ın önerisiyle) otomatik kaydedilir; ship, Kritik
bulgu içeren tur ve **hassas alandaki spec'in her kapısı** insanda kalır. Bu proje aynı ihtiyacı
daha önce ADR-0002 ile çözmüştü: triyaj hassas alanda da ajana devredildi, plan onayı insanda
kaldı. Bu projede spec'lerin çoğu hassas alanlardadır (`docs/domain.md`), yani ANEW'in kuralı tek
başına uygulanırsa triyaj bekleme süresi geri gelir. Ayrıntılı kurallar: `docs/process.md` P2.

## Decision
`AGENTS.md` `**Approvals: auto**` taşır. **Hassas alana dokunmayan** spec'lerde ANEW'in kuralı
aynen geçerlidir (plan kontrolü + `approve-plan --auto`, `gate triage --auto`). **Hassas alandaki**
spec'lerde spec onayı, plan onayı ve SHIP insanda kalır; triyaj ADR-0002'deki gibi ajanda sürer ve
elle `Triaged by: agent (ADR-0002)` diye kaydedilir — **tek istisna:** Kritik bulgu içeren bir tur
insana gelir. ADR-0002 bu karar dışında aynen geçerlidir.

## Consequences
- Kazanç: hassas olmayan küçük işler iki insan kapısıyla (spec, SHIP) ilerler ve her otomatik karar
  `auto` adıyla, araçların (gate, status, doctor) denetlediği biçimde kaydedilir; hassas alanda
  triyaj beklemesi kalkmaya devam eder; en pahalı hata türü (Kritik bulguyu yanlış kapatmak)
  insana döner.
- Bedel / risk:
  - Hassas alanda `scripts/gate --auto` reddeder ve `scripts/status` triyaj için "human" gösterir;
    ajan triyajı elle yazılır, araçlar bu sapmayı denetlemez (Documented). `docs/process.md`
    geçerlidir.
  - ADR-0002'nin "ajan bir bulguyu yanlışlıkla noise sayabilir" riski hassas alanda sürer;
    telafisi değişmedi (gerekçeli kayıt, SHIP özetinde gösterim).

## Alternatives considered
- **Approvals: human + ADR-0002 aynen:** davranış hiç değişmez ama hassas olmayan işlerde plan
  kontrolünün ve `auto` kaydının araç desteği kullanılmaz — seçilmedi.
- **Approvals: auto, ADR-0002 kaldırılır (ANEW aynen):** en uyumlu; projede çoğu spec hassas
  olduğundan her turda insan triyajı beklemesi geri gelir — reddedildi.
- **Kritik bulgu da ajanda kalır:** en hızlı; Kritik bulgu nadirdir ve yanlış kapatılması en
  pahalısıdır — reddedildi.

## Revisit triggers
- ADR-0002'nin tetikleyicileri (yanlış çıkan bir ajan noise/defer kararı, ikinci geliştirici,
  strict mod).
- ANEW, hassas alanda triyajı proje kararıyla devretmeye araç desteği getirirse — elle kayıt
  yerine onu kullan.
