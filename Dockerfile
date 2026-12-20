# Asisteer: tek kapsayıcıda ASP.NET Core uygulaması. Veritabanı ayrı (docker-compose.yml ya da Neon gibi bir servis).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Asisteer/Asisteer.csproj Asisteer/
RUN dotnet restore Asisteer/Asisteer.csproj
COPY Asisteer/ Asisteer/
RUN dotnet publish Asisteer/Asisteer.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
# Npgsql'in yüklemeye çalıştığı Kerberos kütüphanesi; yoksa bağlantı sırasında süreç çökebiliyor.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
# Render gibi servisler önde HTTPS'i kendisi karşılar ve isteği X-Forwarded-* başlıklarıyla iletir.
# Bu ayar, uygulamanın asıl adresi (https) ve ziyaretçinin IP'sini o başlıklardan okumasını sağlar.
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
# Küçük (512 MB) makinelerde daha az bellek: sunucu modu çöp toplayıcı kapalı.
ENV DOTNET_gcServer=0
ENV PORT=8080
# Gömme modeli imaja girmez (~2 GB). Sunucuda /modeller/turkish-e5 klasörüne bağlanır (volume);
# yoksa eşleştirme anlamsal katman olmadan çalışır ve günlüğe uyarı yazılır.
ENV Matching__ModelPath=/modeller/turkish-e5
EXPOSE 8080
# Servis PORT değişkeni verirse o portta dinler.
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT} exec dotnet Asisteer.dll"]
