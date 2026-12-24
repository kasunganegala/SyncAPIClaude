# SyncAPIClaude scripts

<!-- Keep in sync: the Scripts and Database sections are also in the main README.md. Change both files together. -->

The Scripts and Database sections below are the same as in the [main README](../README.md). When you change one file, make the same change in the other.

## Scripts

All scripts are in `scripts/`, work in Windows PowerShell 5.1 and PowerShell 7, and are run from the repository root. They take the database name, login and port from `.env` (through `_Common.ps1`), the same values `docker-compose.yml` uses.

| Script | What it does, why and when |
| --- | --- |
| `Invoke-DevSetup.ps1` | Sets up a new development machine in one go: restores the local dotnet tools, starts the database container, recreates and seeds the database, and builds the solution. Run it after a fresh clone, or when you want to start over from a clean database. `-SkipBuild` leaves out the build. |
| `Start-DevDatabase.ps1` | Starts the PostgreSQL container from `docker-compose.yml` (pulling the image the first time) and waits until it accepts connections. Run it before the API or any database script, for example after a restart of Docker or the machine. |
| `Stop-DevDatabase.ps1` | Stops the database container when you no longer need it, and `-RemoveData` also deletes the data volume so the next start begins empty. |
| `Push-DatabaseSchema.ps1` | Applies the schema SQL from `Infrastructure/Database/Schema`: `001_schemas.sql`, then the table files (one per table) in foreign key order. The SQL files are the source of truth (no EF Core migrations), and the scripts are safe to run again because they use `IF NOT EXISTS`. Run it on a new database, or with `-Recreate` (which drops the database and all its data first) after you change an existing table. |
| `Seed-DevelopmentData.ps1` | Loads the development data in `Infrastructure/Database/Seed`: the first global agent configuration, sample offices, enrolment codes and one dashboard user per role. The API needs the global configuration, and the users and codes let you sign in and enrol a test agent. Run it once after creating the schema on a development database, never on a shared one. |
| `Reset-DevDatabase.ps1` | Drops the development database, applies the schema and loads the seed data, giving you a clean database whenever you need one, for example after a schema change. |
| `Scaffold-DbContext.ps1` | Regenerates the EF Core entities (`Domain/Entities`) and `StagingDbContext.cs` from the database with the local `dotnet-ef` tool, then builds to check that the rest of the code still compiles. This is how entity classes follow the SQL in a database-first project, and hand-written mappings stay safe in `StagingDbContext.Custom.cs`. Run it after every schema change, once the database has the new schema. |
| `New-EnrolmentCode.ps1` | Creates a one-time enrolment code for an office in the development database and prints it, for when you need to enrol another test agent (in production CIGAS Web issues the codes). |
| `Invoke-Tests.ps1` | Runs `dotnet build` and `dotnet test` for the whole solution, and stops at the first failure; run it before you push. |
| `_Common.ps1` | Shared settings (the database values read from `.env`, the container name and connection string) and helper functions that the other scripts load; you never run it directly. |

## Database (database first with .net Scaffold, no EF Core migrations)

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
