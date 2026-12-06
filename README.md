# Kursplassen

Kursplassen is a REST API for managing courses and enrolments. Instructors can create and publish courses. Participants can sign up, log in, and enrol in published courses.

## Technologies

C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, MySQL 8.4, Docker Compose, Swagger UI, and xUnit.

## Run locally

1. Install the .NET 10 SDK and start Docker Desktop.
2. Clone this repository and open a terminal in the solution folder.
3. Create a local `.env` file next to `compose.yaml`:

```dotenv
MYSQL_PASSWORD=local-app-password
MYSQL_ROOT_PASSWORD=local-root-password
```

4. Start MySQL:

```powershell
docker compose up -d
```

5. Set the API connection string using the same app password as in `.env`:

```powershell
dotnet user-secrets set "ConnectionStrings:Kursplassen" "Server=127.0.0.1;Port=3307;Database=kursplassen;User ID=kursplassen_app;Password=local-app-password" --project ./Kursplassen/Kursplassen.csproj
```

6. Once MySQL is ready, apply the database migrations and start the API:

```powershell
dotnet tool restore
dotnet ef database update --project ./Kursplassen/Kursplassen.csproj
dotnet run --project ./Kursplassen/Kursplassen.csproj --launch-profile http
```

Open [Swagger UI](http://localhost:5095/swagger).

## Try the API

1. Register two test accounts with `POST /api/auth/register`. New accounts start as Participants.
2. In your local MySQL console, give one test account the Instructor role. Use the email you registered:

```sql
UPDATE kursplassen.users
SET role = 'Instructor'
WHERE email = 'instructor@example.com';
```

3. Log in as the instructor with `POST /api/auth/login`. Call `GET /api/auth/me` to confirm the role.
4. Create a draft with `POST /api/courses`, then publish it with `POST /api/courses/{id}/publish`. Check that it appears in `GET /api/courses`.
5. In the same Swagger tab, log in as the participant. Enrol with `POST /api/courses/{courseId}/registrations`. A successful enrolment returns `201 Created`. A duplicate enrolment or a full course returns `409 Conflict`.

## Run tests

```powershell
dotnet test ./Kursplassen.sln
```

The xUnit tests check the minimum and maximum password lengths for account registration.
