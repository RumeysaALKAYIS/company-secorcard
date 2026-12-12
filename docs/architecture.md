# Architecture

> Ajanlar planlamadan önce bu dosyayı okur. Burada yazan, karar verilmiş mimaridir.

## System overview

Şirket Karnesi tek bir çok kiracılı SaaS uygulamasıdır: **.NET 10 Web API** (nArchitecture 2.0
Clean Architecture katmanları) + **React SPA** + **PostgreSQL**. Backend tek dağıtım birimi olan
katmanlı bir monolittir; v1 ölçeği (kurum başına ≤10 kullanıcı, ≤2.000 teklif/yıl, karne <2 sn)
servis ayrıştırmasını gerektirmez. nArchitecture; JWT/OTP/Google/Microsoft girişi, rol ve
operation-claim yetkilendirmesi, validation/transaction/logging pipeline'ları ve dinamik sorguyu
hazır verdiği için seçildi. Çok kiracılık tek veritabanı + ortak şema + `OrganizationId` ile
yapılır. Parola saklama nArchitecture'dan ayrılır: ADR-0001.

## Repository layout

```
backend/
  src/    Domain · Application · Persistence · Infrastructure · WebAPI
  tests/  Domain.Tests · Application.Tests · Architecture.Tests · Integration.Tests
frontend/ React 19 + TypeScript + Vite — feature klasörleri:
          karne · teklifler · isler · giderler · hedefler · (ortak: api, ui, auth)
```

nArchitecture Core paketleri **NuGet'ten, `2.0.0` sürümüne sabit** alınır (git submodule değil).
Yükseltme bilinçli bir değişikliktir (spec ile). İskelet `nArchGen new` ile üretilir; CRUD
iskeletleri `nArchGen generate crud` ile üretilebilir — üretilen kod da bu dosyadaki kurallara uyar.

## Modules / components and ownership

| Module | Single responsibility | Owns |
|---|---|---|
| `Domain` | Varlıklar, value object'ler (`Period`, para), durum makineleri ve değişmezler (D3, D4, D6, D8, D15) | Alan modeli |
| `Application` | nArchitecture feature'ları (`Features/<X>/Commands|Queries|Rules`): use case'ler, çok varlıklı iş kuralları, yetki tanımları, validator'lar, karne sorguları (D7) | Use case'ler, repository arayüzleri |
| `Persistence` | EF Core 10 + Npgsql: DbContext, eşlemeler, migration'lar, repository implementasyonları, **kiracı global query filter'ı** | Veritabanı şeması |
| `Infrastructure` | Dış dünya: e-posta (haftalık özet), Excel okuma, dış kimlik sağlayıcıları | Dış entegrasyonlar |
| `WebAPI` | HTTP uç noktaları, kimlik doğrulama, composition root, `BackgroundService`'ler (haftalık özet, 12 ay kayan satır üretimi) | API sözleşmesi (OpenAPI) |
| `frontend` | 5 ekran; OpenAPI'den üretilen TypeScript istemcisiyle WebAPI'yi çağırır | Sunum ve UI durumu |

## Communication rules

- Frontend ↔ backend: yalnızca REST/JSON. TypeScript istemcisi WebAPI'nin OpenAPI tanımından
  **üretilir**; elle yazılmış DTO tipi tutulmaz.
- Controller → yalnızca nArchitecture mediator'a komut/sorgu gönderir; iş mantığı içermez.
- Katmanlar arası çağrı yalnızca içe doğrudur (WebAPI → Application → Domain; Persistence ve
  Infrastructure, Application'daki arayüzleri uygular).
- Zamanlanmış işler v1'de WebAPI süreci içinde `BackgroundService` ile çalışır; mesaj kuyruğu,
  Hangfire, Quartz yoktur.
- Kurum kimliği yalnızca kimliği doğrulanmış kullanıcının token'ından alınır (`docs/security.md`).

## Forbidden dependencies (make them testable)

`backend/tests/Architecture.Tests` (ArchUnitNET) bunları doğrular:

1. `Domain` hiçbir proje katmanına bağımlı değildir (tek izin: `NArchitecture.Core.Persistence`
   içindeki temel `Entity<TId>`).
2. `Application`; `Persistence`, `Infrastructure`, `WebAPI` katmanlarına ve Npgsql / EF Core
   sağlayıcı paketlerine bağımlı değildir.
3. `Persistence` ve `Infrastructure` birbirine ve `WebAPI`'ye bağımlı değildir.
4. Controller'lar `Persistence` tiplerini veya repository'leri doğrudan kullanmaz.
5. Kiracıya ait her varlık (`OrganizationId` taşıyan) bir global query filter'a sahiptir.
6. `IgnoreQueryFilters()` ve ham SQL (`FromSql*`, `ExecuteSql*`) yalnızca `Persistence` içinde,
   `[TenantFilterBypass("<gerekçe>")]` ile işaretli tiplerde kullanılır.
7. Her controller action'ı bir yetki tanımına sahiptir (anonim olanlar açıkça işaretlenir).
8. `DateTime.Now` / `DateTime.UtcNow` / `DateTimeOffset.Now` kullanılmaz; zaman `TimeProvider`'dan.
9. `frontend` veritabanına veya backend iç tiplerine erişmez; yalnızca üretilmiş API istemcisi.

Kural 1 notu (spec 0001): `User`, `RefreshToken`, `OtpAuthenticator`, `EmailAuthenticator`
nArchitecture'ın `NArchitecture.Core.Security.Entities` temel tiplerinden türer; bu ad alanı (ve
`NArchitecture.Core.Security.Enums`) da izinlidir. Başka hiçbir framework/katman bağımlılığı yoktur.

### Kiracı filtresi atlama (kural 5–6)

- Filtre: `BaseDbContext`, `ITenantEntity` uygulayan her varlığa `QueryFilters.Tenant` adlı filtreyi
  (`OrganizationId == ICurrentTenant.OrganizationId`) yansıma ile ekler. Kiracı yoksa sorgu boş
  döner (`WHERE FALSE`). `SaveChanges` ayrıca başka kuruma yazmayı ve kurum değiştirmeyi reddeder.
- İşaret: `[TenantFilterBypass("<gerekçe>")]` — `Persistence.Tenancy.TenantFilterBypassAttribute`
  (yalnızca sınıflar; gerekçe zorunlu). Atlama `IgnoreQueryFilters([QueryFilters.Tenant])` ile
  yalnızca kiracı filtresini kaldırır; soft-delete filtresi kalır.
- Bugünkü kullanıcılar: `Persistence.Repositories.UserRepository` (girişte e-postayla / refresh'te
  kimlikle kullanıcı arama — henüz oturum, dolayısıyla kiracı yok) ve
  `Persistence.Seed.DevelopmentSeeder` (yalnızca Development; demo kurumlarını kurar).

### Starter'dan çıkarılanlar (spec 0001)

- `Users`, `OperationClaims`, `UserOperationClaims` controller'ları, feature'ları, servisleri ve
  tabloları: operation claim'ler artık tek `User.Role`'dan kodda türetilir
  (`RoleOperationClaims`, `docs/security.md`).
- `HashingHelper` ile parola özeti → `IPasswordService` (`PasswordHasher<User>`, ADR-0001).
- nArchitecture `JwtHelper` → `Infrastructure.Security.JwtTokenHelper` (`TimeProvider`, `org` claim).
- nArchitecture istisna middleware'i (istisna mesajını sızdırıyordu) → `WebAPI.Errors.ProblemDetailsMiddleware`.
- `LoggingBehavior` + Serilog dosya logger'ı (repo içine `/logs` yazıyordu); `AllowAnyOrigin` CORS;
  `RevokeToken` komutu (yerine `logout`).

## Veritabanı migration'ları (review 2 N-4, spec 0001)

- Uygulama açılışta veritabanını yalnızca `Database:ApplyMigrationsOnStartup` `true` ise oluşturur
  ve migration'ları uygular (`PersistenceServiceRegistration.ApplyMigrationsAsync`, seed'den önce).
  Varsayılan `false` (`appsettings.json`); yalnız `appsettings.Development.json` `true` yapar.
  `--export-openapi` her durumda veritabanına dokunmadan çıkar.
- **Üretim (ve Development dışı her ortam):** migration ayrı bir dağıtım adımıdır — ör.
  `dotnet ef migrations bundle` ile üretilen paket, DDL yetkisi olan bir kullanıcıyla uygulamadan
  önce çalıştırılır. Uygulamanın çalışma zamanındaki veritabanı kullanıcısı yalnız veri işlemleri
  (DML) yapar; `CREATEDB` ya da DDL yetkisi gerekmez ve verilmez.
- Seed (demo kurumlar) yalnız Development'ta çalışır.
- Entegrasyon testleri veritabanını kendileri oluşturup migrate eder (`TestDatabase`); açılıştaki
  davranış `MigrationsOnStartupTests` ve `DevelopmentSeederTests` ile kanıtlanır.

## Hedefler (spec 0002)

- Tablolar: `Targets` (ay ya da elle çeyrek hedefi; tutar boşsa "hedef yok", satır silinmez),
  `TargetYears` (kurum + mali yıl başına sürüm), `TargetChanges` (tarihçe). Üçü de `ITenantEntity`.
- **Salt ekleme tarihçe (D9, D10):** `ITargetYearStore`'da güncelleme/silme yöntemi yoktur
  (`Architecture.Tests/AppendOnlyTests`); `BaseDbContext` değişmiş ya da silinmiş bir `TargetChange`'i
  kaydetmez; `Targets` migration'ı `TargetChanges` üzerinde UPDATE, DELETE ve TRUNCATE'i reddeden
  tetikleyici kurar (`restrict_violation`). Tablo boşaltma ya da düzeltme gerekirse bu bir spec'tir.
- **Eşzamanlılık (R7):** kayıt, yüklendiği sürümle gelir; sürüm koşullu `ExecuteUpdateAsync` ile
  (`WHERE Version = @beklenen`) tek işlemde artırılır, tutmazsa 409. Yılın ilk kaydındaki yarışı
  `(OrganizationId, FiscalYear)` benzersiz indeksi yakalar.
- Toplamlar, geçerli hedef ve fark yalnız backend'de hesaplanır (`TargetRules`); Karne çeyrek kartı
  aynı kuralı kullanır.

## Deliberately out of scope

- Mikroservis, mesaj kuyruğu, olay kaynağı (event sourcing) — EventLog bir denetim kaydıdır,
  durum kaynağı değildir.
- PostgreSQL Row Level Security (ikinci savunma hattı) → backlog, v2.
- SSO, dış API, muhasebe entegrasyonu, çoklu para birimi, on-prem (PDF §8: v2/v3).
- SSR / Next.js — SPA yeterli; SEO gereksinimi yok.
