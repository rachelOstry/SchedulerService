# ScheduledJobService

ScheduledJobService is a .NET background service and API for scheduling, running, and managing jobs. 
It provides endpoints to create, pause, resume, and delete scheduled jobs, while tracking their execution history.

## Features

- Create jobs with a specified schedule in seconds.
- Background execution of jobs with concurrency control.
- Track the last run, status, and error message for each job.
- Pause, resume, and delete jobs via API endpoints.
- Logs job execution information using built-in logging.

## Requirements

- .NET 8
- SQLite 
- Entity Framework Core

## Project Structure

- ScheduledJobService.sln # Solution file
- ScheduledJobService/ # Main project folder
-- Controllers/
--- `JobsController.cs` # API endpoints for job management
-- Models/
--- `CreateJobRequest.cs`
--- `JobResponse.cs`
--- `JobRunStatus.cs`
--- `JobStatus.cs`
---  Entities/
----  `Job.cs`
----  `JobRun.cs`
-- Data/
--- `JobsDbContext.cs` # EF Core DbContext
-- Migrations/
--- `*` # EF Core migrations (auto-generated)
-- Services/
--- `JobSchedulerService.cs` # Background job scheduler
--- `Program.cs` # App entry point
- ScheduledJobService.Tests/ # Tests project
--- `JobSchedulerTests.cs`
- `README.md`

## How to run the service

1. Ensure a writable `Data` directory exists at the project root (used by SQLite):
   ```bash
   mkdir -p Data
   ```
2. Build and run the service from the `ScheduledJobService` project folder:
   ```bash
   dotnet build
   dotnet run --project ScheduledJobService/ScheduledJobService.csproj
   ```
3. The service exposes HTTP endpoints (Swagger available at `/swagger` in development). The default DB is a SQLite file at `Data/jobs.db`.

### Notes on database/migrations

- The project uses EF Core with SQLite. For quick local runs the database will be created automatically by tests or you can use EF migrations:
  ```bash
  dotnet ef migrations add Initial -p ScheduledJobService -s ScheduledJobService
  dotnet ef database update -p ScheduledJobService -s ScheduledJobService
  ```

## How to run the tests

From the solution folder run:

```bash
dotnet test
```

## Short explanation 

- Project structure: two projects — `ScheduledJobService` (API, `Controllers`, `Services`, `Data`, `Models`) and `ScheduledJobService.Tests` (unit/integration tests). The runtime code lives in `Services` (`JobSchedulerService`), API surface in `Controllers`, and persistence in `Data` (`JobsDbContext`).
- Scheduling mechanism: a `BackgroundService` (`JobSchedulerService`) polls due jobs periodically, attempts to claim each due job, records a `JobRun` entry, executes the job logic, and schedules the next run by updating `NextRunTime`.
- Preventing double execution: claiming is done atomically using a conditional database `UPDATE` (`ExecuteUpdateAsync`) that sets `IsRunning = true` only when `IsRunning == false` (atomic WHERE-based claim)