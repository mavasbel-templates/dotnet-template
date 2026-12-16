# DotNetShowcase catalog service: SDK build, ASP.NET runtime.
# The SQLite store lives under /data (a volume); the app reads it via
# CATALOG_DB_PATH. The service runs as the non-root app user.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY DotNetShowcase.sln ./
COPY Directory.Packages.props Directory.Build.props ./
COPY src/Web/Web.csproj src/Web/
COPY src/Application/Application.csproj src/Application/
COPY src/Domain/Domain.csproj src/Domain/
COPY src/Infrastructure/Infrastructure.csproj src/Infrastructure/
RUN dotnet restore src/Web/Web.csproj
COPY src/Web/. src/Web/
COPY src/Application/. src/Application/
COPY src/Domain/. src/Domain/
COPY src/Infrastructure/. src/Infrastructure/
RUN dotnet publish src/Web/Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
RUN useradd -m app
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080 CATALOG_DB_PATH=/data/catalog.db
VOLUME /data
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Web.dll"]
