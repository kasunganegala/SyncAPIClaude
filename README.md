# SyncAPIClaude

Backend for the CIGAS Auto Syncing Solution (Solution Architecture v3.1), covering:

- **Sync API** (SAD 6.6): enrolment, batch upload, batch status, heartbeat, agent configuration. Agents authenticate with client certificates (mTLS).
- **Configuration Manager API, Agent Gateway and command channel** (SAD 6.9): global and per-office configuration, commands (CONFIG_PUSH, SYNC_NOW, RESYNC, UPDATE_AGENT, PING), broadcast, and a Windows-service gateway that keeps the agents' outbound TLS connection open.
- **Operations dashboard backend** (SAD 6.8): login (local users table), summary, agents list and detail, statistics, actions, audit log, and live updates over SignalR. No UI.

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/Cigas.AutoSync.Domain` | Entities (scaffolded), result pattern, errors, constants |
| `src/Cigas.AutoSync.Application` | CQRS commands, queries and handlers (no MediatR), validation, services |
| `src/Cigas.AutoSync.Infrastructure` | EF Core (Npgsql), Staging DB SQL (`Database/Schema`, `Database/Seed`), security, background jobs, health checks |
| `src/Cigas.AutoSync.WebApi` | Minimal API endpoints (`Endpoints/SyncApiEndpoints.cs`, `ConfigManagerEndpoints.cs`, `DashboardEndpoints.cs`, `DashboardAuthEndpoints.cs`), SignalR hub, auth, ProblemDetails |
| `src/Cigas.AutoSync.AgentGateway` | Agent Gateway host: TLS command channel (port 8443) and internal API (port 7300) |
| `tests/*.UnitTests` | Unit test projects with empty test classes |

## Getting started (development)

Requirements: .NET 10 SDK, Docker, PowerShell 7.

```powershell
./scripts/Invoke-DevSetup.ps1          # tools, database container, schema, seed data, build
dotnet run --project src/Cigas.AutoSync.WebApi --launch-profile https
dotnet run --project src/Cigas.AutoSync.AgentGateway
```

Swagger: https://localhost:7225/swagger. Health: `/health` and `/health/live`.

Development logins (from `Database/Seed/003_dev_dashboard_users.sql`): `admin / Admin@12345`, `ops / Ops@12345`, `hocolombo / HeadOffice@12345`, `treasury / Treasury@12345`.
Development enrolment codes: `DEV-ENROL-0001` (HO-COL-001) and `DEV-ENROL-0002` (SO-COL-011), or create one with `./scripts/New-EnrolmentCode.ps1`.

## Database (database first, no migrations)

The SQL files in `src/Cigas.AutoSync.Infrastructure/Database/Schema` are the source of truth.

1. Change the SQL.
2. `./scripts/Push-DatabaseSchema.ps1 -Recreate`
3. `./scripts/Scaffold-DbContext.ps1` (regenerates `Domain/Entities` and `Infrastructure/Persistence/StagingDbContext.cs`; hand-written code lives in `StagingDbContext.Custom.cs`).

| Script | What it does |
| --- | --- |
| `Start-DevDatabase.ps1` / `Stop-DevDatabase.ps1` | Start or stop the PostgreSQL container (`-RemoveData` deletes the volume) |
| `Push-DatabaseSchema.ps1` | Apply the schema: `001_schemas.sql`, then the table files in `Schema/Sync Tables`, `Cfg Tables`, `Dashboard Tables` and `Audit Tables` (one file per table, named after the table) in foreign key order, then the other scripts (`-Recreate` drops the database first) |
| `Seed-DevelopmentData.ps1` | Apply `Seed/*.sql` |
| `Reset-DevDatabase.ps1` | Recreate, apply schema, seed |
| `Scaffold-DbContext.ps1` | Regenerate entities and DbContext with the local `dotnet-ef` tool |
| `New-EnrolmentCode.ps1` | Create a one-time enrolment code for an office |
| `Invoke-Tests.ps1` | `dotnet build` and `dotnet test` |

## Configuration

All settings are in the `SyncApiConfigurations` section of `appsettings.json` (time zone Asia/Colombo).
