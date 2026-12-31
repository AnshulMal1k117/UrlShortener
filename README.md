# UrlShortener

URL shortener built with C#, ASP.NET Core MVC (.NET 8), Entity Framework Core, and SQL Server.

## Features

- Clean custom design system (`wwwroot/css/site.css`) with inline SVG icons and zero external CDN dependencies
- Validated URL creation (`http://` and `https://`, trimmed, max 2,048 chars) with bounded cryptographic short-code collision retries
- Instant shortened-URL result panel with one-click copy feedback and toast notification
- Recent shortened links table with direct open and copy actions
- Dedicated `/Home/Create` view, styled 404/error pages, `/health` endpoint, and basic security headers

## Configuration

Update `ConnectionStrings:DefaultConnection` in `UrlShortener/appsettings.json` (or set the `ConnectionStrings__DefaultConnection` environment variable) to point to your SQL Server / LocalDB instance.

## Database Setup

```powershell
dotnet ef database update --project UrlShortener/UrlShortener.csproj
```

## Run

```powershell
dotnet run --project UrlShortener/UrlShortener.csproj
```

Open the displayed URL, paste an `http://` or `https://` link, and submit to generate a `/SUrl/{shortCode}` redirect link.

## Build & Test

```powershell
dotnet build UrlShortener.sln
dotnet test UrlShortener.sln
```
