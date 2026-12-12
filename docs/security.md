# Security

> Ajanların her planda ve review'da uyduğu temel kurallar. Hassas alanlar: `docs/domain.md`.

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Backend: yerelde `dotnet user-secrets` / `.env`, sunucuda ortam değişkeni. `appsettings*.json`
  dosyaları repoya girer ama **sır içermez** (JWT imza anahtarı, veritabanı parolası, OAuth
  client secret, SMTP parolası → ortam değişkeni).
- Test veritabanı bağlantısı `SECORCARD_TEST_PG` ortam değişkenindedir.

## Input & output
- Her komut/sorgu bir FluentValidation validator'ına sahiptir ve nArchitecture validation
  pipeline'ından geçer; tutarlar ≥ 0, `numeric(18,2)` sınırında, dönem `YYYY-MM`.
- `OrganizationId`, `CreatedBy` gibi sunucu alanları istek gövdesinden **asla** alınmaz.
- **Excel içe aktarım:** dosya ≤ 5 MB, satır ≤ 5.000; yalnızca `.xlsx`; formül hücreleri hesaplanmış
  değer olarak okunur, formül çalıştırılmaz; hatalı satırlar satır numarasıyla raporlanır, kısmi
  aktarım kullanıcı onayıyla yapılır.
- **Dışa aktarım (Excel/CSV):** `=`, `+`, `-`, `@`, tab veya CR ile başlayan hücre metinleri
  formül enjeksiyonuna karşı kaçışlanır.
- Frontend: React'in varsayılan kaçışlaması; `dangerouslySetInnerHTML` yasak.
- Hata yanıtları ProblemDetails'tir; stack trace, SQL, iç tip adı, başka kurumun verisi sızmaz
  (`docs/conventions.md` "Error handling").
- **Loglama:** parola, token, refresh token, OTP **asla** loglanmaz; e-posta adresleri maskelenir
  (`m***@alan.com`). Tutarlar loglanabilir, müşteri iletişim bilgisi loglanmaz.

## AuthN / AuthZ
- **Kimlik doğrulama:** nArchitecture Core.Security — JWT access token (15 dk) + refresh token
  (**httpOnly, Secure, SameSite=Strict** cookie, sunucuda yalnız SHA-256 özeti saklı, rotasyonlu ve atomik); e-posta + parola,
  Google ve Microsoft ile giriş. SSO v2.
- **Parola saklama:** nArchitecture `HashingHelper` (tek tur HMACSHA512) **kullanılmaz**;
  `PasswordHasher<T>` (PBKDF2-HMAC-SHA512, ≥100.000 iterasyon, sabit süreli karşılaştırma) —
  **ADR-0001**.
- **Varsayılan yasak:** her endpoint bir operation-claim yetki tanımı taşır; tanımsız endpoint'i
  mimari test yakalar. Anonim uç noktalar (giriş, token yenileme) açıkça işaretlenir.
- **Kurum izolasyonu (D12):** kurum kimliği yalnızca token'dan alınır; EF global query filter
  her sorguya uygular. Başka kurumun kaydı → **404** (403 varlığı sızdırır).
- **Rol–işlem matrisi** (v1; bir izin listesidir — değişikliği mini-spec ister):

| İşlem | sahip | satış | finans | görüntüleyici |
|---|---|---|---|---|
| Karne ve tüm listeleri okuma | ✔ | ✔ | ✔ | ✔ |
| Müşteri ekle/düzenle | ✔ | ✔ | ✔ | — |
| Teklif aç, revize et, sonuçlandır | ✔ | ✔ | — | — |
| İş aç / dağıtım şablonu / plan satırı düzenle | ✔ | ✔ | ✔ | — |
| Tahsilat işaretle | ✔ | — | ✔ | — |
| Gider gir/düzenle | ✔ | — | ✔ | — |
| Hedef koy/değiştir | ✔ | — | — | — |
| Excel içe aktarım | ✔ | ✔ | ✔ | — |
| Kullanıcı ve kurum ayarları | ✔ | — | — | — |

### Rol → operation claim eşlemesi (spec 0001)
Her kullanıcının `User.Role` alanında **tek** rolü vardır (`Owner`=sahip, `Sales`=satış,
`Finance`=finans, `Viewer`=görüntüleyici). Rol, girişte access token'a nArchitecture operation
claim'leri olarak yazılır; istekler `ISecuredRequest.Roles` ile kontrol edilir (eksik claim → 403,
oturumsuz → 401). Geçersiz oturum (yanlış kimlik bilgisi, kullanılamayan refresh token, token'daki
kullanıcı/kurum artık yok) `SessionInvalidException` ile **her zaman 401**'dir — istekte geçerli bir
Bearer başlığı olsa bile; 403 yalnız eksik operation claim içindir. Eşlemenin kod karşılığı: `backend/src/Application/Services/Security/RoleOperationClaims.cs`
— matrisin parçasıdır, aynı izin listesi kuralı geçerlidir. Kullanıcı/claim düzenleyen uç nokta yoktur
(starter'ın Users/OperationClaims/UserOperationClaims uçları kaldırıldı); `OperationClaims` /
`UserOperationClaims` tabloları da yoktur.

| Operation claim | Owner | Sales | Finance | Viewer | Matris satırı |
|---|---|---|---|---|---|
| `Scorecard.Read` | ✔ | ✔ | ✔ | ✔ | Karne ve tüm listeleri okuma |
| `Customers.Read` | ✔ | ✔ | ✔ | ✔ | Karne ve tüm listeleri okuma |
| `Customers.Write` (ekle, düzenle, sil) | ✔ | ✔ | ✔ | — | Müşteri ekle/düzenle (silme düzenleme sayılır) |
| `Targets.Write` (ay ve elle çeyrek hedefi koy, değiştir, kaldır) | ✔ | — | — | — | Hedef koy/değiştir (spec 0003); hedefleri okumak `Scorecard.Read` ile |

Hedef uçları (spec 0002): `GET /api/targets/{mali yıl}` → `Scorecard.Read`; `PUT /api/targets/{mali yıl}`
→ `Targets.Write`. Tarihçe kaydını değiştiren ya da silen uç yoktur (D9, D10).

`GET /api/me` yalnız oturum ister (claim gerektirmez). Access token ayrıca `org` claim'inde kurum
kimliğini taşır; `ICurrentTenant` kurumu yalnız buradan okur. Yeni bir özellik kendi claim'ini bu
tabloya ve `RoleOperationClaims`'e aynı değişiklikte ekler.

## Dependencies
- Yeni NuGet veya npm paketi **insan onayıyla** eklenir (plan onayında açıkça listelenir).
- Kontrol: lisans (MIT, Apache-2.0, BSD, ISC kabul; GPL/AGPL/SSPL yok), aktif bakım (son 12 ayda
  sürüm), bilinen açık yok.
- `dotnet list package --vulnerable --include-transitive` ve `npm audit --omit=dev
  --audit-level=high` `scripts/check` adımıdır (walking skeleton'da devreye girer).
- Sürümler sabitlenir: NuGet merkezi paket yönetimi (`Directory.Packages.props`), npm
  `package-lock.json`.

## Personal data (KVKK)
- Kişisel veri: kullanıcı ad/e-posta, müşteri iletişim bilgisi. Yalnızca ürünün işlevi için tutulur;
  loglarda maskelenir. Aydınlatma metni ve silme talebi süreci → `specs/backlog.md`.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
