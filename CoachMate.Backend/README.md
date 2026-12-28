# CoachMate backend

ASP.NET Core .NET 10 solution for the existing MySQL `coachmate_dev` schema. EF Core is used for mapping and queries only. No migrations, `EnsureCreated`, or schema-changing startup code is included.

## Configure local connection

### Local environment file

The backend loads `CoachMate.Backend/.env` in Development. The local file contains the verified connection string and is ignored by Git. `.env.example` is a placeholder template. Values may be JSON-quoted to preserve special characters. This file currently supports only `ConnectionStrings__CoachMateDb`; it does not execute scripts or expand variables.

Configuration priority: command-line options > process environment variables > backend `.env` > User Secrets/appsettings. The `.env` file is not copied into build/publish output and is not loaded in Production.

From `E:\coachmate-project`:

```powershell
dotnet run --project .\CoachMate.Backend\src\CoachMate.API
# Or verify database access without starting the server:
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project .\CoachMate.Backend\src\CoachMate.API --no-launch-profile -- --verify-database
```

### User Secrets with hidden password entry (Windows)

From `E:\coachmate-project` run:

```powershell
& .\CoachMate.Backend\tools\Set-LocalDatabaseSecret.ps1
$env:ASPNETCORE_ENVIRONMENT = 'Development'
Remove-Item Env:ConnectionStrings__CoachMateDb -ErrorAction SilentlyContinue
dotnet run --project .\CoachMate.Backend\src\CoachMate.API --no-launch-profile -- --verify-database
```

Enter the same MySQL username and password used in DBeaver. The password prompt is hidden; JSON is passed to the Secret Manager through standard input. Do not use `dotnet user-secrets list` in shared output, because it prints secret values. User Secrets are stored outside the repository in the local user profile and are not encrypted.

The verification command exits 0 only after connecting to `coachmate_dev`, materializing at most one record from each of 32 mapped tables, executing a foreign-key JOIN, rolling back a read-only transaction and passing the database health check. Empty tables validate query execution but do not validate conversion of nonempty row values. No row contents or passwords are printed. This command does not start the HTTP server.

Start the API and check HTTP readiness in another PowerShell window:

```powershell
dotnet run --project .\CoachMate.Backend\src\CoachMate.API --no-launch-profile --urls http://127.0.0.1:5080
# In a second window:
Invoke-WebRequest http://127.0.0.1:5080/health/ready | Select-Object StatusCode, Content
```

Expected HTTP result: `200` and `Healthy`. Keep `ASPNETCORE_ENVIRONMENT=Development` in the terminal starting the API so the default configuration loads User Secrets.

Set a local environment variable (recommended for this shell session):

```powershell
$env:ConnectionStrings__CoachMateDb = 'Server=127.0.0.1;Port=3306;Database=coachmate_dev;User ID=YOUR_MYSQL_USER;Password=YOUR_PASSWORD;'
dotnet run --project src/CoachMate.API
```

Or use .NET User Secrets from the API project directory:

```powershell
dotnet user-secrets init --project src/CoachMate.API/CoachMate.API.csproj
dotnet user-secrets set 'ConnectionStrings:CoachMateDb' 'Server=127.0.0.1;Port=3306;Database=coachmate_dev;User ID=YOUR_MYSQL_USER;Password=YOUR_PASSWORD;' --project src/CoachMate.API/CoachMate.API.csproj
```

Enter the local credential directly in your own terminal. Do not commit it or paste it into source files.

Readiness is exposed at `/health/ready`; liveness is `/health/live`. Both are GET endpoints. The readiness check calls `CanConnectAsync` and returns no connection details.

## Verification

```powershell
dotnet test CoachMate.Backend.slnx
dotnet build CoachMate.Backend.slnx --no-restore
```
