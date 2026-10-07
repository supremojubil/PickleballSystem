# Pickleball Management System — Step 1

Solution skeleton + multi-tenancy foundation + authentication (.NET 8, MySQL via Pomelo, JWT).
The Blazor `PickleballSystem.Web` project is added in a later step.

## 1. Create the solution file

From this folder:

    dotnet new sln -n PickleballSystem
    dotnet sln add src/PickleballSystem.Domain/PickleballSystem.Domain.csproj
    dotnet sln add src/PickleballSystem.Application/PickleballSystem.Application.csproj
    dotnet sln add src/PickleballSystem.Infrastructure/PickleballSystem.Infrastructure.csproj
    dotnet sln add src/PickleballSystem.Api/PickleballSystem.Api.csproj

## 2. Configure secrets (never commit these)

    cd src/PickleballSystem.Api
    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=pickleball_dev;User=YOUR_USER;Password=YOUR_PASSWORD"
    dotnet user-secrets set "Jwt:SigningKey" "REPLACE-WITH-A-RANDOM-STRING-OF-AT-LEAST-32-CHARACTERS"

Optional first system administrator (created at startup if it does not exist):

    dotnet user-secrets set "SystemAdmin:Email" "admin@example.com"
    dotnet user-secrets set "SystemAdmin:Password" "ChangeMe123"

## 3. Create the initial migration

    dotnet tool install --global dotnet-ef --version 8.0.11
    cd src/PickleballSystem.Api
    dotnet ef migrations add InitialCreate --project ../PickleballSystem.Infrastructure --startup-project .

In Development, `Database:ApplyMigrationsOnStartup` is true, so the database is created/updated
when the API starts. In production, apply migrations as a deployment step instead.

## 4. Run and test (Swagger opens at /swagger)

1. POST /api/auth/register-organization  -> returns a token (owner of a new organization with a "Main Branch")
2. Click "Authorize" in Swagger and paste the token
3. GET /api/auth/me                      -> shows organization id, role and permissions
4. POST /api/auth/login                  -> same result for an existing account
5. Register a second organization and confirm the two get different organization ids
