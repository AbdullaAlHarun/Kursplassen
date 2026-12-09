# Kursplassen

Kursplassen is a REST API for managing courses and enrolments. Instructors can create and publish courses. Participants can sign up, log in, and enrol in published courses.

## Technologies

C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, MySQL 8.4, Docker Compose, Swagger UI, and xUnit.

## Run locally

1. Install the .NET 10 SDK and start Docker Desktop.
2. Extract the submission ZIP and open a PowerShell terminal in the folder containing `Kursplassen.sln`.
3. Create a local `.env` file next to `compose.yaml` with these values.

   ```dotenv
   MYSQL_PASSWORD=local-app-password
   MYSQL_ROOT_PASSWORD=local-root-password
   ```

4. Start MySQL.

   ```powershell
   docker compose up -d
   ```

5. Set the API connection string using the same app password as in `.env`.

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Kursplassen" "Server=127.0.0.1;Port=3307;Database=kursplassen;User ID=kursplassen_app;Password=local-app-password" --project ./Kursplassen/Kursplassen.csproj
   ```

6. Generate a local JWT signing key and save it in .NET user secrets.

   ```powershell
   $keyBytes = New-Object byte[] 32
   $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
   $rng.GetBytes($keyBytes)
   $rng.Dispose()
   $jwtKey = [Convert]::ToBase64String($keyBytes)
   dotnet user-secrets set "Jwt:SigningKey" $jwtKey --project ./Kursplassen/Kursplassen.csproj
   ```

7. Once MySQL is ready, apply the database migrations and start the API.

   ```powershell
   dotnet tool restore
   dotnet ef database update --project ./Kursplassen/Kursplassen.csproj
   dotnet run --project ./Kursplassen/Kursplassen.csproj --launch-profile http
   ```

Open [Swagger UI](http://localhost:5095/swagger) and check that the [health endpoint](http://localhost:5095/health) returns `Healthy`. With an empty database, [the course list](http://localhost:5095/api/courses) returns `[]` before you add demo data.

A separate checkout on the same machine can share .NET user secrets with the original checkout. Use a fresh local database when checking migrations from scratch.

## Database design

The project uses EF Core code-first migrations. Instructors own courses, and registrations link participants to courses. Cancelling a registration keeps its history and releases a seat.

## Create demo data and try the API

Open `Kursplassen/Kursplassen.http` in Rider and run the four registration requests. Then promote the two instructor accounts in your local MySQL database before running the login requests.

```sql
UPDATE kursplassen.users
SET role = 'Instructor'
WHERE email IN ('instructor@example.test', 'other-instructor@example.test');
```

Copy each login response's `accessToken` into its matching variable in the HTTP client for local use. Keep the placeholders in the submitted file. In Swagger, paste the token into **Authorize** and replace it when switching accounts.

Create and publish the one-seat course with the first instructor. Choose a future UTC start and end if the sample dates have passed. Use the returned course ID for publishing and enrolment. Use the returned registration ID for cancellation.

The examples cover public course listing, instructor ownership, validation, enrolment, cancellation, and rebooking. For a last-seat check, use a fresh published course with capacity one and two different participants. Send both enrolment requests concurrently and expect one `201 Created` and one `409 Conflict`. Course details should show one active enrolment and zero available seats.

## Authentication rate limits

Login and registration each allow five requests per minute per IP address. Separate limits allow a few normal retries and slow down repeated login attempts and account creation. Requests above the limit receive `429 Too Many Requests`.

## Run tests

```powershell
dotnet test ./Kursplassen.sln
```

The suite includes four registration password-validation cases and an integration test that starts the API and checks that `GET /health` returns `200 OK` and `Healthy`. The integration test uses test-only configuration and does not require a running MySQL server.

## AI reflection

I built Kursplassen in Rider and tested it using Swagger, PowerShell, and xUnit.

I used ChatGPT for code suggestions, troubleshooting, and help drafting documentation. I reviewed the suggestions and checked them against my project. For example, I tested the course filter with a course that had already started to confirm the expected behaviour. ChatGPT could suggest expected results, but I had to verify them against the API running on my machine.