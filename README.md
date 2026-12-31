# UrlShortener

URL shortener built with C#, ASP.NET Core MVC (.NET 8), Entity Framework Core, and SQL Server.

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
