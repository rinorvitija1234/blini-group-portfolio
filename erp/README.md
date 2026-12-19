# Blini Group ERP

This local portfolio demo connects a React and TypeScript client to an ASP.NET Core 10 API backed by PostgreSQL. The interface is in Albanian. The optional Windows client hosts the same interface in a WebView2 window.

## A short tour

1. In [the API domain](apps/api/Domain/BusinessRules.cs), inspect how stock checks and invoice line totals work. [Three unit tests](tests/BliniGroup.Api.Tests/BusinessRulesTests.cs) cover stock limits, an administrator override, and the order of discount and VAT calculations.
2. [InventoryService](apps/api/Services/InventoryService.cs) records movements and balances within database transactions. [The data model](apps/api/Data/AppDbContext.cs) maps entities and indexes, and [the migrations](apps/api/Data/Migrations/) build the schema.
3. The [web application](apps/web/src/) and [desktop host](apps/desktop/MainForm.cs) share one local API. The sample database starts with two warehouses, a customer, a supplier and two products. One product is below its minimum quantity so the low-stock view has an example to display.

## Build and test

Use the .NET 10 SDK, Node.js 22.12+ and npm. Run these commands from the `erp` directory. The backend unit tests run without a database.

```sh
dotnet test tests/BliniGroup.Api.Tests
npm ci
npm run build
```

## Run the demo

Create an empty local PostgreSQL database owned by a dedicated demo user. Use a disposable database because the API applies pending schema migrations and seeds the initial data at startup. Keep the API on localhost.

In PowerShell 7.4 or newer, enter a local Npgsql connection string in the format `Host=localhost;Database=blini_demo;Username=demo;Password=<your local password>`. Choose a fresh administrator password of 14 to 72 ASCII characters. The commands below keep these values in this terminal session. The first successful database setup creates the administrator account.

```powershell
$env:ConnectionStrings__DefaultConnection = Read-Host 'Local demo database connection string' -MaskInput
$env:Seed__AdminPassword = Read-Host 'Demo administrator password' -MaskInput
$env:Jwt__AccessSecret = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:Jwt__RefreshSecret = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet run --project apps/api --launch-profile BliniGroup.Api
```

In a second terminal, run `npm run dev -w @blini/web`. Visit [localhost:5173](http://localhost:5173) and sign in with `demo@example.com` and the administrator password you chose. The [database health endpoint](http://localhost:4000/api/system/health) reports whether PostgreSQL is connected.

## Optional Windows client

The desktop launcher requires Windows 10 or newer and the WebView2 runtime. After the web build, copy the contents of `apps/web/dist` into `apps/api/wwwroot`. Restart the local API with the same environment variables, then run `dotnet run --project apps/desktop` in the other terminal.

This development copy uses synthetic records and omits deployment files, operational data, passwords and signing keys. No live sales, payments or customer records are needed.
