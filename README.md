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

PowerShell aç ve proje klasörüne geç. Repo başka bir yerdeyse `cd` satırındaki yolu kendi klasörünle değiştir:

```powershell
cd C:\Users\b\source\repos\new_Asisteer\Asisteer
dotnet run --launch-profile http --project Asisteer
```

Tarayıcıda **http://localhost:5019** adresini aç.

Visual Studio kullanıyorsan `Asisteer.slnx` dosyasını aç, profil olarak **http** seç ve çalıştır.

## Google OAuth

Google ile kayıt için Cloud Console'da bir web istemcisi aç. Yönlendirme adresine `http://localhost:5019/giris/google/yanit` yaz. Client ID ve Client secret değerlerini PowerShell'de proje klasöründen gir. `BURAYA_CLIENT_ID` ve `BURAYA_CLIENT_SECRET` yerine Google'ın verdiği değerleri koy:

```powershell
cd C:\Users\b\source\repos\new_Asisteer\Asisteer
dotnet user-secrets set "Auth:Google:ClientId" "BURAYA_CLIENT_ID" --project Asisteer
dotnet user-secrets set "Auth:Google:ClientSecret" "BURAYA_CLIENT_SECRET" --project Asisteer
```

Bu değerler GitHub'a gitmez. Repoyu kopyalayan herkes aynı iki satırı kendi bilgisayarında çalıştırır. Anahtarlar yazıldıktan sonra site yeniden başlatılır. Anahtar yokken kullanıcı adı ve şifreyle kayıt çalışır.
