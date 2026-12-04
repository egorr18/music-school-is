# Збирання: SDK-образ компілює та публікує застосунок
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json MusicSchool.sln ./
COPY src/MusicSchool.Web/MusicSchool.Web.csproj src/MusicSchool.Web/
RUN dotnet restore src/MusicSchool.Web/MusicSchool.Web.csproj
COPY src/ src/
RUN dotnet publish src/MusicSchool.Web/MusicSchool.Web.csproj -c Release -o /app --no-restore

# Запуск: легкий runtime-образ без SDK, від імені непривілейованого користувача
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "MusicSchool.Web.dll"]
