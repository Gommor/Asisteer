# Asisteer: tek kapsayıcıda ASP.NET Core uygulaması. Veritabanı ayrı (docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Asisteer/Asisteer.csproj Asisteer/
RUN dotnet restore Asisteer/Asisteer.csproj
COPY Asisteer/ Asisteer/
RUN dotnet publish Asisteer/Asisteer.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Asisteer.dll"]
