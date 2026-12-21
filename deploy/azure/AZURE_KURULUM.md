# Asisteer'i Azure sanal makinesine kurma

Neden: Render'ın ücretsiz planı (512 MB bellek, kalıcı disk yok) eşleştirme modelini (turkish-e5, 2,2 GB) çalıştıramaz.
Model olmadan motor anlamsal katmansız çalışır (konu uyumu ve "anlamca yakın" eşleşme olmaz). Azure for Students kredisiyle
4 GB bellekli bir Linux makine bu sorunu çözer. Veritabanı Neon'da kalır.

Yapı: Azure Linux makine → Docker → `app` (Asisteer) + `caddy` (otomatik HTTPS). Model makinede `/opt/asisteer/modeller`.

## 1. Hesap (sen)

1. https://azure.microsoft.com/free/students adresinden okul e-postanla Azure for Students'ı etkinleştir (kart istemez).
2. Portalda (https://portal.azure.com) "Subscriptions" altında "Azure for Students" aboneliğini ve kalan krediyi gör.

## 2. Sanal makineyi oluştur (sen, portalda)

"Virtual machines" → "Create" → "Azure virtual machine":

| Alan | Değer |
|---|---|
| Subscription | Azure for Students |
| Resource group | Yeni: `asisteer` |
| Virtual machine name | `asisteer` |
| Region | **Austria East**, Zone 3. Öğrenci aboneliğinin "Allowed resource deployment regions" politikası yalnızca Austria East, Denmark East, Switzerland North, Spain Central, UAE North bölgelerine izin veriyor (21.12) |
| Image | Ubuntu Server 24.04 LTS - x64 Gen2 |
| Size | **Standard_B2as_v2** (2 vCPU, 8 GB, ~63 $/ay). 2,2 GB model + .NET için 8 GB seçildi; 4 GB B2als_v2 ~31,5 $/ay |
| Authentication | SSH public key, kullanıcı adı `azureuser`, "Generate new key pair" (indirilen `.pem` dosyasını sakla) |
| Inbound ports | SSH (22), HTTP (80), HTTPS (443) |
| Disks | OS disk 64 GB, Standard SSD yeterli |

"Review + create" → "Create". Anahtar dosyasını indir (ör. `Downloads\asisteer_key.pem`).

Makine açılınca: makinenin sayfasında **DNS name** → "Configure" → etiket olarak `asisteer` yaz → Save.
Adres `asisteer.austriaeast.cloudapp.azure.com` olur. Alan adı (asisteer.org) açılana kadar bunu kullanacağız.

Kredi koruması: "Cost Management" → "Budgets" ile 20 $'lık bir bütçe uyarısı kur. Makineyi kullanmadığın günlerde "Stop" ile
durdurabilirsin (durdurulmuş makine işlemci ücreti yazmaz, yalnızca disk).

## 3. Makineye bağlan (Windows PowerShell)

```powershell
icacls "$env:USERPROFILE\.ssh\asisteer_key.pem" /inheritance:r /grant:r "$($env:USERNAME):R"
ssh -i "$env:USERPROFILE\.ssh\asisteer_key.pem" azureuser@asisteer.austriaeast.cloudapp.azure.com
```

## 4. Kurulum (makinede)

```bash
git clone https://github.com/Gommor/Asisteer.git   # master (eslestirme-v2 birlestikten sonra)
cd Asisteer
bash deploy/azure/kurulum.sh
exit   # docker grubu için bir kez çık, yeniden ssh ile bağlan
```

## 5. Modeli kopyala (bilgisayardan, PowerShell)

```powershell
scp -i "$env:USERPROFILE\.ssh\asisteer_key.pem" -r C:\Users\b\source\repos\new_Asisteer\Asisteer\modeller\turkish-e5 azureuser@asisteer.austriaeast.cloudapp.azure.com:/opt/asisteer/modeller/
```

2,2 GB; bağlantı hızına göre birkaç dakika ile yarım saat arası.

## 6. Ayarlar ve başlatma (makinede)

```bash
cd ~/Asisteer/deploy/azure
cp ornek.env .env
nano .env        # SITE_DOMAIN, DB_CONNECTION (Neon) ve anahtarları yaz; Ctrl+O, Enter, Ctrl+X
cd ~/Asisteer
docker compose -f deploy/azure/docker-compose.yml --env-file deploy/azure/.env up -d --build
docker compose -f deploy/azure/docker-compose.yml logs -f app   # "Eşleştirme modeli yüklendi" satırını bekle
```

Uyarı: v2 dalı açılışta veritabanı göçlerini uygular. Neon bağlantısıyla başlatmak canlı veritabanını v2 şemasına geçirir;
bu, canlıya almanın kendisidir. Render (eski model) aynı Neon'a bağlıysa önce Render'ı durdur ya da önce ayrı bir Neon
dalıyla dene.

Kontrol: tarayıcıda `https://asisteer.austriaeast.cloudapp.azure.com/saglik`.

## 7. Sonrası

- Google girişi: Google Cloud Console'da yetkili yönlendirme adreslerine `https://<SITE_DOMAIN>/giris/google/donus` ekle.
- Güncelleme: makinede `cd ~/Asisteer && git pull && docker compose -f deploy/azure/docker-compose.yml --env-file deploy/azure/.env up -d --build`.
- asisteer.org açılınca: Namecheap DNS'te A kaydı → makinenin genel IP'si; `.env`'de `SITE_DOMAIN=asisteer.org`, yeniden başlat.
- Render: Azure çalıştığı doğrulanınca durdurulur (ya da bir süre yedek kalır).
