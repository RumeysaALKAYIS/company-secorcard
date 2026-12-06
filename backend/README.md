# Backend — Şirket Karnesi (.NET 10 + nArchitecture 2.0)

Katmanlar ve kurallar: `docs/architecture.md`. Komutlar repo kökünden çalışır.

## Yerel yapılandırma (sırlar repoya girmez)

`appsettings*.json` sır içermez. Geliştirmede değerler `dotnet user-secrets` ile
(`WebAPI` projesinin `UserSecretsId`: `secorcard-webapi`) ya da ortam değişkeniyle verilir:

| Anahtar | Ne için | Örnek komut |
|---|---|---|
| `ConnectionStrings:BaseDb` | PostgreSQL bağlantısı (Npgsql biçimi). Development'ta boşsa `SECORCARD_DEV_PG` ortam değişkeni kullanılır. | `dotnet user-secrets set "ConnectionStrings:BaseDb" "Host=localhost;Port=5432;Database=secorcard_dev;Username=…;Password=…" --project backend/src/WebAPI` |
| `TokenOptions:SecurityKey` | JWT imza anahtarı (HS512), **en az 64 karakter**, rastgele. | `dotnet user-secrets set "TokenOptions:SecurityKey" "<64+ karakter>" --project backend/src/WebAPI` |
| `DevelopmentSeed:Password` | Demo kullanıcılarının ortak parolası (yalnız Development). | `dotnet user-secrets set "DevelopmentSeed:Password" "<parola>" --project backend/src/WebAPI` |
| `WebAPIConfiguration:AllowedOrigins` | CORS izinli kökenler (kimlik bilgisiyle). Boş = cross-origin yok. | `appsettings.Development.json` (sır değildir) |

Ortam değişkeni karşılıkları `__` ile yazılır (ör. `TokenOptions__SecurityKey`).

## Demo verisi (yalnız Development)

Uygulama Development ortamında açılırken `DevelopmentSeeder` şunları oluşturur (tekrar açılışta
çoğaltmaz; diğer ortamlarda hiç çalışmaz):

| Kurum | Kullanıcı | Rol |
|---|---|---|
| Demo Kurum A | `ayse@demokurum-a.test` — Ayşe Yılmaz | Sahip (`Owner`) |
| Demo Kurum A | `mehmet@demokurum-a.test` — Mehmet Demir | Görüntüleyici (`Viewer`) |
| Demo Kurum B | `can@demokurum-b.test` — Can Kaya | Sahip (`Owner`) |

Parola: `DevelopmentSeed:Password`. Kurumların mali yılı Ocak'ta başlar, saat dilimi `Europe/Istanbul`.

## Çalıştırma

```sh
dotnet run --project backend/src/WebAPI --launch-profile WebAPI.Console.Development
```

Development'ta açılışta veritabanı yoksa oluşturulur ve migration'lar seed'den önce uygulanır
(`ApplyMigrationsAsync`; `Database:ApplyMigrationsOnStartup` yalnız `appsettings.Development.json`'da
`true`). Diğer ortamlarda uygulama veritabanını oluşturmaz ve migrate etmez: migration ayrı dağıtım
adımıdır (ör. `dotnet ef migrations bundle`, DDL yetkili kullanıcıyla) — `docs/architecture.md`
"Veritabanı migration'ları".

## Testler

Repo kökünden, önce derleme: `dotnet build backend/Secorcard.slnx -c Release`. Anahtar adları:
kökteki `.env.example`.

- Hızlı (entegrasyon hariç): `sh scripts/backend-tests.sh --filter-not-trait "Category=Integration"`
- Entegrasyon (gerçek PostgreSQL): `SECORCARD_TEST_PG` ortam değişkeni (libpq URI; bakım veritabanı,
  ör. `postgresql://user:pass@localhost:5432/postgres`). Her çalıştırma `secorcard_test_<runId>`
  veritabanını oluşturur, migration'ları uygular, sonunda siler; 1 saatten eski artıkları başta temizler.
  `sh scripts/backend-tests.sh --filter-trait "Category=Integration"`

`scripts/backend-tests.sh` seçim sıfır test çalıştırırsa kırmızıdır.

Ayrıntı: `docs/testing.md`.
