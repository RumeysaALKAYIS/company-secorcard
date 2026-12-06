# ADR 0001 — Parolalar nArchitecture HashingHelper yerine PasswordHasher<T> ile saklanır

- Status: Accepted
- Date: 2026-12-06

## Context
Backend nArchitecture 2.0 üzerine kuruluyor (`docs/architecture.md`). `NArchitecture.Core.Security`
içindeki `HashingHelper`, parolayı rastgele anahtarlı **tek tur HMACSHA512** ile saklıyor ve
doğrulamada `SequenceEqual` ile karşılaştırıyor. HMACSHA512 hızlı bir özet fonksiyonudur: veritabanı
sızarsa parolalar GPU ile saniyede milyarlarca denemeyle kırılabilir; `SequenceEqual` sabit sürede
çalışmaz. Ürün e-posta + parola girişini v1'de sunuyor ve kurumların finansal verisini koruyor
(`docs/domain.md`, Sensitive areas: kimlik ve yetki).

## Decision
Parolalar ASP.NET Core'un `PasswordHasher<T>` sınıfıyla (`Microsoft.Extensions.Identity.Core`;
PBKDF2-HMAC-SHA512, ≥100.000 iterasyon, sabit süreli karşılaştırma) saklanır ve doğrulanır;
nArchitecture'ın `HashingHelper`'ı parola için kullanılmaz. nArchitecture'ın JWT, refresh token,
OTP ve rol/claim altyapısı aynen kullanılır.

## Consequences
- Kazanç: endüstri standardı, ayarlanabilir maliyetli parola özeti; Microsoft'un bakımında; sürüm
  bilgisini hash içinde taşıdığı için iterasyon sayısı ileride artırılabilir (`SuccessRehashNeeded`).
- Bedel: nArchitecture'ın kullanıcı/giriş kodunda (starter'ın `User` varlığı ve auth servisleri)
  hash alanları ve doğrulama çağrısı uyarlanır; `nArchGen upgrade`/starter güncellemelerinde bu
  sapma elle korunur. Girişte ~50–100 ms ek CPU maliyeti (kasıtlı).

## Alternatives considered
- **nArchitecture HashingHelper'ı olduğu gibi kullanmak** — en az iş; ancak hızlı özet + sabit
  süreli olmayan karşılaştırma, kimlik verisi sızıntısında kabul edilemez risk.
- **Argon2id (ör. Konscious/Isopoh paketleri)** — teknik olarak daha güçlü (bellek-sert), ama
  üçüncü taraf paket ve bakım riski ekler; PBKDF2 (yüksek iterasyon) bu segment için yeterli ve
  framework içi.
- **ASP.NET Core Identity'nin tamamı** — nArchitecture'ın kullanıcı/claim modeliyle çakışır; yalnız
  hasher bileşeni yeterli.

## Revisit triggers
- nArchitecture Core.Security güvenli bir parola özeti (PBKDF2/Argon2) sunarsa.
- Bir uyum/denetim gereksinimi Argon2id veya belirli bir algoritma şart koşarsa.
- SSO'ya (v2) geçişle yerel parolalar kalkarsa.
