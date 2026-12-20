# Asisteer

Öğrencilerle akademisyenleri proje ilanları üzerinden buluşturan site. Akademisyen ilan verir, öğrenci profilini kurar, platform uygun ilanları sıralar. Öğrenci başvurur, kararı akademisyen verir; kabul edilen başvuru proje takibine (ara görüşme, değerlendirme, referans mektubu) dönüşür.

ASP.NET Core MVC (.NET 10), EF Core ve PostgreSQL, Google ile giriş, SendGrid ile e-posta ve Google Gemini ile yapay zekâ destekli CV okuma, ilan özeti ve uyum yazısı. İlan–öğrenci eşleştirmesi yapay zekâ servisine gitmez: sunucuda kurallar, beceri ağacı ve yerel bir Türkçe gömme modeliyle hesaplanır.

## Kurulum

1. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
2. [PostgreSQL](https://www.postgresql.org/download/). Kurulumda `postgres` kullanıcısına verdiğin şifreyi sakla. Sunucu **5432** portunda çalışır.

Depoyu indir, depo klasöründe bir terminal aç ve veritabanı şifresini bir kez yaz. `SIFRE` yerine kendi şifreni koy:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=asisteer_mvc;Username=postgres;Password=SIFRE" --project Asisteer
```

Veritabanı ve tablolar ilk açılışta kendiliğinden oluşur. Şema EF Core migration'larıyla yönetilir (`Asisteer/Data/Migrations`); uygulama açılırken eksik migration'ları uygular. Migration'lardan önce kurulmuş eski bir veritabanı da ilk açılışta bir kez uyumlu hâle getirilir.

Model değişince yeni migration:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add DegisiklikAdi --project Asisteer -o Data/Migrations
```

Gizli değerlerin hepsi `dotnet user-secrets` ile bilgisayarında saklanır ve GitHub'a gitmez. `appsettings.json` içindeki anahtar alanları boş kalmalı; doldurulursa uygulama açılmaz.

## Çalıştırma

Depo klasöründe:

```powershell
dotnet run --launch-profile http --project Asisteer
```

Tarayıcıda **http://localhost:5019** adresini aç.

Visual Studio kullanıyorsan `Asisteer.slnx` dosyasını aç, başlangıç projesi olarak **Asisteer**, profil olarak **http** seç ve çalıştır.

## Eşleştirme modeli

Eşleştirmenin anlamsal katmanı yerel çalışan [`ytu-ce-cosmos/turkish-e5-large`](https://huggingface.co/ytu-ce-cosmos/turkish-e5-large) modelini (MIT lisansı, ONNX biçiminde, yaklaşık 2,2 GB) kullanır. Model GitHub'a ve Docker imajına girmez; depo kökündeki `modeller/turkish-e5/` klasöründe durur. Klasör yoksa site yine çalışır, eşleştirme anlamsal katman olmadan (tam eşleşme ve beceri ağacıyla) yapılır ve günlüğe uyarı yazılır.

Modeli hazırlamak için Hugging Face'ten indirip ONNX'e çevir (Python 3.11; `torch`, `transformers`, `sentencepiece`, `onnx` paketleri):

```powershell
python tools/ModelHazirla/onnx_cevir.py <indirilen_klasor> modeller/turkish-e5 tools/ModelHazirla/asisteer_model.turkish-e5.json
```

`asisteer_model.json` modelin parçalayıcı ayarlarını ve modele özgü kosinüs eşiklerini taşır. Başka bir klasör için `Matching:ModelPath`, iş parçacığı sayısı için `Matching:Threads` ayarı kullanılır (varsayılan: çekirdek sayısının yarısı, en çok 8). Model site açılırken arka planda yüklenir.

## İsteğe bağlı servisler

Aşağıdaki anahtarlar olmadan da site çalışır; yalnızca ilgili özellik kapalı kalır.

### Google ile giriş

Google Cloud Console'da bir web istemcisi aç. Yönlendirme adresine `http://localhost:5019/giris/google/yanit` yaz. `BURAYA_CLIENT_ID` ve `BURAYA_CLIENT_SECRET` yerine Google'ın verdiği değerleri koy:

```powershell
dotnet user-secrets set "Auth:Google:ClientId" "BURAYA_CLIENT_ID" --project Asisteer
dotnet user-secrets set "Auth:Google:ClientSecret" "BURAYA_CLIENT_SECRET" --project Asisteer
```

Anahtar yokken Google düğmesi görünmez; kullanıcı adı ve şifreyle kayıt çalışır.

### Yapay zekâ (Google Gemini)

[Google AI Studio](https://aistudio.google.com/apikey)'dan bir API anahtarı al:

```powershell
dotnet user-secrets set "Gemini:ApiKey" "BURAYA_ANAHTAR" --project Asisteer
```

Anahtar yokken CV ve belgeler yerelde, kurallarla okunur; ilan özeti, uyum yazısı ve yapay zekâ sıralaması kapalıdır. Kullanıcı açık rıza vermeden hiçbir veri modele gönderilmez. Gönderilen metinde kişisel bilgiler maskelenir, talimat benzeri ifadeler süzülür ve modelin cevabı ekrana gelmeden denetlenir; ayrıntılar sitedeki Gizlilik sayfasında.

### E-posta (SendGrid)

Başvuru bildirimleri, e-posta doğrulama ve şifre sıfırlama e-postaları SendGrid ile gider:

```powershell
dotnet user-secrets set "Email:SendGridApiKey" "BURAYA_ANAHTAR" --project Asisteer
dotnet user-secrets set "Email:FromAddress" "gonderen@alanadin.com" --project Asisteer
```

Gönderen adresin SendGrid'de doğrulanmış olması gerekir. E-postaların okul sunucularında karantinaya düşmemesi için kendi alan adını SendGrid'de doğrulat (Settings → Sender Authentication) ve DNS'e SPF, DKIM ve DMARC kayıtlarını ekle. Anahtar yokken e-posta gönderilmez, site çalışmaya devam eder. Geliştirme ortamında (`dotnet run` ile) anahtar yoksa e-postaların konusu ve içindeki bağlantılar konsola yazılır; şifre sıfırlama ve e-posta doğrulama böylece yerelde denenebilir.

### ORCID ile bağlanma (akademisyen ve öğrenci)

[ORCID Developer Tools](https://orcid.org/developer-tools)'tan ücretsiz bir Public API istemcisi aç; yönlendirme adresi `http://localhost:5019/hesap/orcid/yanit`. Deneme için ORCID'in sandbox ortamını kullanabilirsin:

```powershell
dotnet user-secrets set "Auth:Orcid:ClientId" "APP-XXXXXXXX" --project Asisteer
dotnet user-secrets set "Auth:Orcid:ClientSecret" "BURAYA_SECRET" --project Asisteer
dotnet user-secrets set "Auth:Orcid:Sandbox" "true" --project Asisteer
```

Bağlanan akademisyenin profilinde doğrulanmış ORCID iD ve ORCID'deki son yayınları görünür. Anahtar yokken düğme görünmez.

### Site adresi ve yöneticiler

E-postalardaki bağlantılar için sitenin adresi ve yönetim paneline (`/yonetim`) girebilecek kullanıcı adları:

```powershell
dotnet user-secrets set "Site:BaseUrl" "https://alanadin.com" --project Asisteer
dotnet user-secrets set "Yonetim:Kullanicilar" "kullanici_adim" --project Asisteer
```

Yönetici, kullanıcı adı listeye eklendikten sonra çıkış yapıp yeniden girince paneli görür.

## Docker ile

Uygulama ve PostgreSQL tek komutla:

```powershell
docker compose up --build
```

Tarayıcıda **http://localhost:8080** adresini aç. Eşleştirme modeli `modeller/` klasöründen kapsayıcıya salt okunur bağlanır. Anahtarları depo klasöründe bir `.env` dosyasına yazabilirsin (`GEMINI_API_KEY`, `SENDGRID_API_KEY`, `EMAIL_FROM`, `GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET`, `ADMIN_USERNAMES`); `.env` GitHub'a gitmez.

## Testler

```powershell
dotnet test
```

Testlerin çoğu sınıf ve servis düzeyindedir: erişim kuralları, kişisel veri maskeleme, talimat süzgeci, model çıktısı denetimi, eşleşme, hesap, son başvuru, mesaj ve şikâyet kuralları. Gerçek Gemini'ye ya da SendGrid'e bağlanmazlar.

Uçtan uca testler gerçek uygulamayı ve PostgreSQL'i çalıştırır; boş bir veritabanı adresi verilirse çalışır, verilmezse atlanır:

```powershell
$env:ASISTEER_TEST_DB = "Host=localhost;Database=asisteer_e2e;Username=postgres;Password=SIFRE"
dotnet test
```

## Gerçek Gemini denemesi

`tools/GercekGeminiDeneme` güvenlik katmanını gerçek modele karşı dener: talimat saldırıları, normal istekler ve anahtarın yalnızca istek başlığında gittiği. Anahtarı yukarıdaki `Gemini:ApiKey` ayarından okur; tüm kişi verileri uydurmadır.

```powershell
dotnet run --project tools/GercekGeminiDeneme
```

Sonuç `tools/GercekGeminiDeneme/sonuc/sonuc.md` dosyasına yazılır. `--sahte` seçeneği modele bağlanmadan dener, `--bolum=A` yalnızca bir bölümü çalıştırır.

## Proje yapısı

| Klasör | İçerik |
|---|---|
| `Asisteer/Controllers` | Sayfalar: giriş, öğrenci ve akademisyen profili, ilanlar, başvurular, projeler |
| `Asisteer/Services` | İş kuralları: eşleşme, başvuru, bildirim, e-posta kuyruğu, arka plan işleri (`BackgroundJobs`), Gemini istemcisi ve güvenlik katmanı (`PiiMasker`, `PromptGuard`, `LlmOutputGuard`, `StudentDataAccess`) |
| `Asisteer/Data` | Veri modeli, veritabanı bağlamı ve migration'lar |
| `Asisteer.Tests` | xUnit testleri |
| `tools/GercekGeminiDeneme` | Gerçek modelle güvenlik denemesi |
| `tools/EslestirmeDegerlendirme` | Eşleştirmenin test kümesiyle değerlendirilmesi ve ayarı (puanla, degerlendir, ayarla, kalibre) |
| `tools/ModelHazirla` | Gömme modelini ONNX'e çevirme betiği ve model ayar dosyası |
