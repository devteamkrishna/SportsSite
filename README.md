# SportsSite

ASP.NET Core (**.NET 8**) web app using **Umbraco CMS 13**.

## Prerequisites

- **.NET SDK 8.x**
- Optional: **Visual Studio 2022** (or VS Code)

## Run locally

From the project root:

```bash
dotnet restore
dotnet build
dotnet run
```

Then open the URL printed in the console (typically `https://localhost:xxxx`).

## Umbraco backoffice

Umbraco’s backoffice is usually available at:

- `/umbraco`

Example:

- `https://localhost:xxxx/umbraco`

## Configuration

Configuration is typically stored in `appsettings.json` (and environment overrides like `appsettings.Development.json`).

This project references:

- **SendGrid** (email)
- **PayPalCheckoutSdk** (payments)

If you use API keys/secrets for these services, prefer setting them via **User Secrets** or environment variables rather than committing them to source control.

## Solution / project

- Solution: `SportsSite.sln`
- Project: `SportsSite.csproj`

