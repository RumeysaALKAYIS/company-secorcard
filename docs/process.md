# Process — proje süreç özelleştirmeleri

> Bu proje için ANEW akışına eklenen veya ANEW'den sapan kurallar. Karar: **ADR-0002**
> (2026-12-06, insan kararı); `Approvals: auto` ile birlikte çalışması: **ADR-0003** (2026-12-12). Burada yazan, `workflows/` ve `.claude/commands/` içindeki genel
> metinle çeliştiğinde **bu dosya geçerlidir**; diğer her konuda ANEW aynen geçerlidir.

## P1 — Mockup (UI içeren her spec)
1. **ANALYZE:** UI içeren her spec için ajan, brief'in görsel dilinde (`sirket-karnesi-domain-brief.pdf`
   §5: koyu yan menü, mavi vurgu, kahraman sayı kartları, tablo + yan panel düzeni, `tr-TR` biçim,
   ₺ tutarlar) bir **Claude artifact** mockup üretir. Mockup, spec'in "User experience" bölümündeki
   **her durumu** (boş, yükleniyor, hata, başarılı, yetki yok) gösterir.
2. Mockup repoya kopyalanmaz; spec'in "User experience" bölümüne **Design:** satırı olarak
   artifact bağlantısı yazılır (ANEW-0008, ANEW-0006).
3. **Spec onayı mockup onayını kapsar** — ayrı gate yoktur. Mockup değişirse spec yeniden onaylanır.
4. Mockup ile ekranlar arasında bilgi mimarisi (bölümler, sıralama, kahraman sayılar) bağlayıcıdır;
   piksel birebirliği değil.
5. **VERIFY:** her ekran/durumun ekran görüntüsü mockup'ın aynı durumuyla **yan yana** SHIP
   galerisinde gösterilir; sapmalar listelenir. Durumların davranışını component testleri kanıtlar
   (`docs/testing.md`).

## P2 — Bulgu triyajı ajana devredilmiştir
`AGENTS.md` `**Approvals: auto**` taşır (ANEW-0013). Kapsam (ADR-0003):

- **Hassas alana dokunmayan spec:** ANEW'in kuralı aynen geçerlidir — plan onayı bağımsız plan
  kontrolüyle (`## Plan check`, `./scripts/gate approve-plan NNNN --auto`), triyaj reviewer'ın
  önerisiyle `./scripts/gate triage NNNN --review|--verify --auto`. Aşağıdaki 1–5 uygulanmaz.
- **Hassas alandaki spec** (`docs/domain.md`): ANEW bu spec'te her kapıyı insana verir; bu
  projede **triyaj** aşağıdaki 1–5'e göre ajandadır (değişmez kural 6'daki onay, bu kalıcı insan
  kararıyla verilir). `scripts/gate --auto` burada reddeder ve `scripts/status` triyaj için
  "human" gösterir; ajan kararı elle yazar. **Kritik bulgu içeren tur insana gelir.**

1. **High ve medium** bulgular: ajan reviewer'ın önerisini (veya en uygun seçeneği) seçer, triyajı
   kendisi yapar ve düzeltmeyi **insan onayı beklemeden** uygular. Ajan, bir bulguyu gerekçesini
   yazarak noise olarak da kapatabilir.
2. **Low ve diğer** bulgular: ajan **en az 2 düzeltme turu** yapar, onay beklemez. 2 turdan sonra
   hâlâ açık olan bulgular `specs/backlog.md`'ye yazılır (`Deferred by: agent (ADR-0002)`); insan
   sonra karar verir.
3. Her düzeltme turundan sonra review, fix diff'i üzerinde yeniden koşar (reviewer alt ajanı;
   üretici ≠ doğrulayıcı kuralı aynen geçerli). R-06 (3. turdan sonra) geçerlidir.
4. Her otomatik triyaj kararı planın `## Triage` bölümüne yazılır: bulgu, karar
   (real/noise/defer), gerekçe, `Triaged by: agent (ADR-0002)`.
5. **İnsan kapıları:** spec onayı (mockup dahil), plan onayı, **SHIP** ve Kritik bulgu içeren
   triyaj turu insanda kalır. SHIP
   kapısında otomatik triyaj kararlarının özeti (özellikle noise ve defer olanlar) gösterilir.

## P3 — Paralel koşular (worktree)
1. **PLAN:** plan, dosya kümeleri ayrık ve aralarında sıra bağımlılığı olmayan adımları
   `Parallel group: <A|B|…>` ile işaretler; ortak dosyaya (ör. `Directory.Packages.props`,
   `package.json`, migration'lar, DbContext) dokunan adımlar paralel gruba giremez. Plan onayı
   grupları da onaylar.
2. **BUILD:** her paralel grup kendi git worktree'sinde, ayrı bir alt ajanla (isolation: worktree)
   koşar; her biri kendi kapsamında `./scripts/check --fast` yeşil bırakır. Gruplar feature
   branch'ine **sırayla** birleştirilir; birleşik sonuçta `./scripts/check` (full) koşar — kanıt
   yalnız budur.
3. **Bağımsız spec'ler** (walking skeleton sonrasında) kendi `feature/<NNNN>-…` branch'lerinde ve
   worktree'lerinde paralel yürüyebilir; her biri kendi gate'lerinden geçer. Spec numarası
   `./scripts/number spec` ile alınır (çakışmayı önler).
4. Worktree'ler repo dışında açılır ve iş bitince kaldırılır (Evidence policy, kural 4).
