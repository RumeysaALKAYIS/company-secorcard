# ADR 0002 — Süreç özelleştirme: mockup, devredilmiş triyaj, paralel worktree

- Status: Accepted
- Date: 2026-12-06

## Context
ANEW lite akışı her UI spec'i için bir tasarım bağlantısı ister ama tasarım üretmez (ANEW-0008);
bulgu triyajını insanın otomatikleşmeyen iki kapısından biri sayar; adımları tek oturumda sırayla
koşar. Proje sahibi tek kişidir ve hız istemektedir; brief (`sirket-karnesi-domain-brief.pdf` §5)
somut bir görsel dil verir. Ayrıntılı kurallar: `docs/process.md`.

## Decision
1. UI içeren her spec için ajan ANALYZE'da bir Claude artifact mockup üretir; spec'e Design
   bağlantısı olarak girer; spec onayı mockup onayını kapsar; VERIFY ekranları mockup'la kıyaslar.
2. Review/verify bulgularının triyajı ajana devredilir: high/medium ajan tarafından önerilen en
   uygun seçenekle kabul edilip insan onayı beklenmeden uygulanır; low ve diğerleri en az 2
   düzeltme turu alır, kalanlar backlog'a gider ve insan sonra karar verir. Spec, plan ve SHIP
   kapıları insanda kalır.
3. Bağımsız plan adımları ve walking skeleton sonrası bağımsız spec'ler paralel git
   worktree'lerinde, ayrı alt ajanlarla koşar; kanıt birleşik sonuçtaki full check'tir.

## Consequences
- Kazanç: tasarım spec onayında görünür ve VERIFY'ın kıyaslayacağı bir hedefi olur; triyaj
  beklemesi kalkar; bağımsız işler paralel ilerler.
- Bedel / risk (bilinçli kabul edildi):
  - ANEW'in triyaj kapısı kalkar. Ajan bir bulguyu yanlışlıkla **noise** sayıp kapatabilir (ek
    kısıt seçilmedi); bu proje bulgularının çoğu hassas alanlarda (kurum izolasyonu, para,
    yetki) çıkar. Telafi: her karar planın `## Triage` bölümünde gerekçeli durur ve SHIP kapısında
    özetlenir. `scripts/doctor` bu sapmayı denetlemez (Documented).
  - Paralel alt ajanlar soğuk başlar: token maliyeti artar; birleştirme çakışması riski plan
    grubundaki dosya ayrıklık kuralıyla sınırlanır.
  - Mockup her UI spec'ine ANALYZE'da süre ekler.
  - `.claude/commands/` ve `workflows/` metinleri ANEW'in genel kuralını anlatmaya devam eder;
    çelişkide `docs/process.md` geçerlidir (AGENTS.md bunu işaret eder).

## Alternatives considered
- **ANEW varsayılanı (insan triyajı):** en güvenli; tek kişilik projede her turda bekleme yaratır —
  reddedildi.
- **Devredilmiş triyaj + ajan high/medium'u noise sayamaz:** önerildi; insan ek kısıtsız sürümü
  seçti.
- **Devredilmiş triyaj, hassas alan hariç:** en güvenli devretme; daha yavaş — seçilmedi.
- **Ayrı mockup onay kapısı:** bir tur daha bekleme — spec onayına katıldı.

## Revisit triggers
- SHIP kapısında ajanın noise/defer kararlarından biri yanlış çıkarsa (özellikle hassas alanda) —
  "ajan high/medium'u noise sayamaz" kısıtını ekle.
- Ekibe ikinci geliştirici katılırsa veya mod `strict`'e geçerse — triyaj insana döner.
- Paralel birleştirmeler tekrar tekrar çakışırsa — yalnız spec düzeyinde paralelliğe in.
