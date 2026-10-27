# Asisteer

Öğrencilerle akademisyenleri proje ilanları üzerinden buluşturan site. Akademisyen ilan verir, öğrenci profilini kurar, platform uygun ilanları sıralar. Öğrenci başvurur, kararı akademisyen verir.

## Kurulum

1. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
2. [PostgreSQL](https://www.postgresql.org/download/windows/). Kurulumda `postgres` kullanıcısına verdiğin şifreyi sakla. Sunucu **5432** portunda çalışır.

Depoyu indir, klasöründe PowerShell aç ve veritabanı şifresini bir kez yaz. `SIFRE` yerine kendi şifreni koy:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=asisteer_mvc;Username=postgres;Password=SIFRE" --project Asisteer
```

Veritabanı ve tablolar ilk açılışta kendiliğinden oluşur.

## Çalıştırma

```powershell
dotnet run --launch-profile http --project Asisteer
```

Tarayıcıda **http://localhost:5019** adresini aç.

Visual Studio kullanıyorsan `Asisteer.slnx` dosyasını aç, profil olarak **http** seç ve çalıştır.

## Giriş

Şifre yok. E-posta adresine gelen bağlantıyla girilir. Geliştirme ortamında SendGrid anahtarı yoksa bu bağlantı ekranda gösterilir. Anahtar eklenince bağlantı yalnızca e-postayla gider.
