# Conventions

> Yalnızca gerçek kurallar: her kural araçla zorlanır (tercih edilen) ya da review'da kontrol edilir.

## Language
- Chat language (interviews, sessions): Turkish
- Document language (docs/, specs, plans, ADRs, review and verify reports): Turkish
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: **English** — alan terimlerinin kod adları
  `docs/domain.md` sözlüğündeki "Kod adı" sütunundan alınır. Kullanıcıya görünen metin Türkçedir.
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.

## Language & framework versions
- Backend: **.NET 10 (LTS)**, C# 14, ASP.NET Core 10, **EF Core 10** + Npgsql 10.
  SDK sürümü ve test çalıştırıcısı (Microsoft.Testing.Platform) kökteki `global.json` ile sabitlenir.
- nArchitecture: **`NArchitecture.Core.*` 2.0.0** (NuGet, sabit sürüm) · **nArchGen 2.2** (dotnet tool).
  nArchitecture 2.0: `NArchitecture.Core.Mediator` (MediatR yok), Mapperly (AutoMapper yok).
- Veritabanı: **PostgreSQL 18**.
- Frontend: **React 19**, **TypeScript** (strict), **Vite**, **Node 26 (LTS)**, **npm**
  (`frontend/package-lock.json` commit edilir; `npm ci`).
- Test: xUnit v3 + Microsoft Testing Platform, Moq, ArchUnitNET; Vitest + React Testing Library + MSW.

## Naming
- C#: standart .NET adlandırması (PascalCase tipler/üyeler, `_camelCase` private alanlar, `I`
  önekli arayüzler). nArchitecture feature düzeni:
  `Application/Features/<Plural>/Commands/<Action>/<Action><Entity>Command.cs`,
  `.../Queries/<Name>/...`, `.../Rules/<Entity>BusinessRules.cs`, `.../Constants/`.
- Frontend: bileşenler `PascalCase.tsx`, hook'lar `useX.ts`, diğer modüller `camelCase.ts`;
  feature klasörleri `frontend/src/features/<feature>/`.
- Test sınıfı `<Birim>Tests`; test metodu `<Durum>_<BeklenenSonuç>`
  (ör. `LastRevisionAmount_BecomesContractAmount`). Bir iş kuralını doğrulayan test
  `[Trait("Rule", "D8")]` taşır. Entegrasyon testleri `[Trait("Category", "Integration")]` taşır
  (`docs/testing.md`).
- Branch ve commit: `docs/git.md`.

## Error handling
- Tek desen: `WebAPI.Errors.ProblemDetailsMiddleware` (nArchitecture'ın middleware'inin yerine, `docs/architecture.md`) → **ProblemDetails (RFC 7807)**.
  `BusinessException` → 400 · `ValidationException` → 400 (alan bazında hatalar) ·
  `SessionInvalidException` (oturum yok/geçersiz, hatalı kimlik bilgisi) → 401 · `AuthorizationException` (eksik operation claim) → 403 · `NotFoundException` → 404 (ayrıntı: `docs/security.md`).
- İş kuralı ihlali `Features/<X>/Rules` içinde `BusinessException` fırlatır; mesaj anahtarı
  `Constants` içinde, Türkçe metni nArchitecture YAML localization dosyasındadır.
- Başka kurumun kaydı istendiğinde **404** döner (varlığı sızdırmamak için, `docs/security.md`).
- Kullanıcıya **asla** stack trace, SQL, iç tip adı veya başka kurumun verisi dönmez. Beklenmeyen
  hata: genel Türkçe mesaj + korelasyon kimliği; ayrıntı yalnızca logda.
- Frontend: her ekran boş / yükleniyor / hata / başarılı / yetki yok durumlarını ayrı gösterir;
  ProblemDetails alan hataları ilgili form alanına yazılır.

## Data rules
- **Para:** C# `decimal`, PostgreSQL `numeric(18,2)`. `double`/`float` para için yasak. Toplamları
  yalnızca backend hesaplar; frontend yalnızca biçimlendirir (`tr-TR`, bin ayracı, varsayılan
  kuruşsuz gösterim) ve aritmetik yapmaz.
- **Taksit yuvarlaması (D8):** N eşit taksitte her taksit 2 basamağa aşağı yuvarlanır, kalan fark
  son taksite eklenir; satır toplamı sözleşme tutarına tam eşittir.
- **Dönem:** `Period` value object'i (`YYYY-MM`); veritabanında ayın ilk günü olarak `date`.
- **İş tarihleri** (tahsilat, gider, sözleşme başlangıcı): `DateOnly` / `date`.
- **Zaman damgaları:** UTC, `DateTimeOffset` / `timestamptz`. Gösterimde kurumun saat dilimi
  (varsayılan `Europe/Istanbul`).
- **"Bugün":** yalnızca enjekte edilen `TimeProvider` üzerinden; kurumun saat dilimine göre
  hesaplanır (D6). `DateTime.Now` yasak.
- **Kimlikler:** birincil anahtar Guid v7 (`Guid.CreateVersion7()`). İnsan okunur numaralar
  (`TKF-2026-041`, `İŞ-055`) ayrı sütunda, kurum bazında benzersiz indeksli. URL'lerde Guid.
- **Silme:** salt ekleme kayıtlarında (QuoteRevision, EventLog, hedef tarihçesi) update/delete
  yoktur. Diğer varlıklarda nArchitecture soft delete (`DeletedDate`).
- **Kiracı:** kiracıya ait her varlık `OrganizationId` taşır; değeri yalnızca sunucu atar.

## Known traps
- `ToUpper()`/`ToLower()`/`string.Compare` sunucu kültürü `tr-TR` iken `i`↔`İ` dönüşümü yapar
  (`"invoice".ToUpper()` → `"İNVOİCE"`) — kod içi işlemlerde `ToUpperInvariant()` ve
  `StringComparison.Ordinal` kullan; kültürlü biçim yalnız gösterimde — from bootstrap 2026-12-06.
- `IgnoreQueryFilters()` ve ham SQL (`FromSql*`) kiracı filtresini sessizce atlar (D12) — yalnızca
  `Persistence` içinde `[TenantFilterBypass]` ile işaretli yerde — from bootstrap 2026-12-06.
- Npgsql, `Kind` ≠ `Utc` olan `DateTime`'ı `timestamptz`'ye yazarken çalışma anında hata verir —
  zaman damgalarında `DateTimeOffset` veya UTC `DateTime` kullan, `TimeProvider`'dan al —
  from bootstrap 2026-12-06.
- xUnit v3 + Microsoft Testing Platform'da eski `dotnet test --filter` sözdizimi farklı davranır;
  yanlış bir argüman hata vermeden 0 test çalıştırabilir — check.conf'taki her test adımının
  çalıştırdığı test sayısını doğrula — from bootstrap 2026-12-06.
- `İŞ-055` gibi Türkçe karakterli numaralar URL, dosya adı ve Excel içe aktarımında kodlama /
  normalizasyon sorunu çıkarır — saklarken ve ararken Unicode NFC + ordinal karşılaştırma; URL'de
  Guid — from bootstrap 2026-12-06.
- PostgreSQL Windows kurulumunda `initdb`, `Turkish_Türkiye.1254` gibi ASCII dışı locale adlarını
  reddeder — `--locale C` ile kur (sıralama ve karşılaştırma uygulamada `tr-TR` ile yapılır) —
  from plan 0001 (A-1), 2026-12-06.
- `dotnet test --solution` trait filtresiyle eşleşmeyen projelerde 8 ("sıfır test") ile çıkar;
  `--ignore-exit-code 8` tek başına tüm seçim boşken de yeşil verir — test adımları
  `scripts/backend-tests.sh` ile çalışır, toplam 0 ise kırmızı — from plan 0001, 2026-12-06.
- Microsoft Testing Platform özeti Linux/CI terminalinde ANSI renk kodu taşır (`ESC[m  total: 60`);
  satır başına bağlı bir desen sayıyı kaçırır ve yeşil koşuyu "sıfır test" sanar — çıktıyı
  ayrıştırmadan önce renk kodlarını temizle; Windows'ta görünmez, CI'da görünür —
  from VERIFY (spec 0001), 2026-12-07.
- Kökte `global.json` yoksa `dotnet` en yeni SDK'ya (11) düşer ve `dotnet test --solution` eski
  VSTest moduna geçer (MSB1001) — `global.json` repo kökündedir — from plan 0001, 2026-12-06.
- nArchitecture `UpdateAsync` (`DbContext.Update`) her sütunu daha önce okunan değerlerle yazar ve
  arada eşzamanlı yazılmış bir sütunu (ör. `ReplacedByToken`) ezer — durum geçişlerinde (iptal,
  rotasyon, onay) yalnız ilgili sütunları yazan koşullu `ExecuteUpdateAsync`
  (`WHERE Id = @id AND <beklenen durum>`) kullan; ardından gelen kararı izlenen kopyadan değil
  veritabanından oku — from review 2 (spec 0001), 2026-12-06.

## Enforced by tooling
- C# derleyicisi: `Nullable=enable`, `TreatWarningsAsErrors=true` (`backend/Directory.Build.props`) — `backend-build`.
- CSharpier 1.3.0 biçim kontrolü (`dotnet csharpier check backend`, A-2) — `backend-format`.
- TypeScript `strict` (`tsc -b --noEmit`) — `web-typecheck`; ESLint `--max-warnings 0` — `web-lint`.
- Mimari kurallar ve yasaklar: `backend/tests/Architecture.Tests` (`docs/architecture.md`) — `backend-unit-tests`.
- API sözleşmesi: üretilmiş istemci backend'le eşleşir (`scripts/api-contract.sh`) — `api-contract`.
- Bağımlılık açıkları: `backend-vulnerable`, `web-audit`.
