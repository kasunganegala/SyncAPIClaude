# SyncAPIClaude

## Table of contents

- [Summary](#summary): What the solution does and which parts it covers.
  - [Technology stack](#technology-stack): The frameworks, database and tools the solution is built with.
- [Solution layout](#solution-layout): The projects in the solution and what each one is for.
- [Local Deployment](#local-deployment): How to run the solution on your own machine.
  - [Prerequisites](#prerequisites): What to install before you start.
  - [Part A: run from source](#part-a-run-from-source): Run everything with dotnet run for daily development.
  - [Part B: host on local IIS](#part-b-host-on-local-iis): Host the Web API in IIS and the gateway as a Windows service.
  - [How the Web API reads agent certificates under IIS](#how-the-web-api-reads-agent-certificates-under-iis): How agent certificates reach the app and are checked.
- [Scripts](#scripts): What each PowerShell script does and when to run it.
- [Database (database first with .net Scaffold, no EF Core migrations)](#database-database-first-with-net-scaffold-no-ef-core-migrations): How to change the database schema and update the entities to match.
- [Configuration](#configuration): Which settings live in appsettings.json and which in .env.
- [Environment settings (.env)](#environment-settings-env): Every .env setting, who uses it and what it should be.
- [QA, UAT, Staging, Production deployment](#qa-uat-staging-production-deployment): How to set up each environment after development.
  - [What changes per environment](#what-changes-per-environment): Which settings files to change and which to leave alone.
  - [Moving from development to another environment](#moving-from-development-to-another-environment): The differences between development and the other environments.
  - [Step 1: prepare the database](#step-1-prepare-the-database): Create the database, tables and application login.
  - [Step 2: create the certificates](#step-2-create-the-certificates): Create, name and place the four certificates.
  - [Step 3: fill in the .env file](#step-3-fill-in-the-env-file): The .env values for each environment.
  - [Step 4: publish and install](#step-4-publish-and-install): Publish both apps and install them on the servers.
  - [Step 5: add the first data](#step-5-add-the-first-data): Add the first agent configuration, administrator and offices.
  - [Step 6: check the deployment](#step-6-check-the-deployment): Confirm that everything works, and plan certificate renewals.

## Summary
Backend for the CIGAS Auto Syncing Solution (Solution Architecture v3.1), covering:

- **Sync API**: enrolment, batch upload, batch status, heartbeat, agent configuration. Agents authenticate with client certificates (mTLS).
- **Configuration Manager API, Agent Gateway and command channel**: global and per-office configuration, commands (CONFIG_PUSH, SYNC_NOW, RESYNC, UPDATE_AGENT, PING), broadcast, and a Windows-service gateway that keeps the agents' outbound TLS connection open.
- **Operations dashboard backend**: login (local users table), summary, agents list and detail, statistics, actions, audit log, and live updates over SignalR. No UI.

### Technology stack

| Area | Technology |
| --- | --- |
| Platform | .NET 11, C# 15 |
| Architecture | Clean Architecture (Domain, Application, Infrastructure and host projects), with CQRS commands, queries and handlers and no MediatR |
| Web API | ASP.NET Core Minimal APIs, SignalR for live updates |
| API reference | Microsoft.AspNetCore.OpenApi document with the Scalar UI (Development only) |
| Database | PostgreSQL 19, in Docker for development |
| Data access | EF Core 11 with Npgsql, database first (entities scaffolded with `dotnet-ef`) |
| Agent Gateway | Kestrel TLS connections, running as a Windows service |
| Authentication | Client certificates (mTLS) for agents, a cookie login for the dashboard |
| Validation | FluentValidation |
| Logging | Serilog (console and daily JSON files) |
| Tests | xUnit v3 on Microsoft.Testing.Platform |
| Hosting | IIS for the Web API, a Windows service for the gateway |
| Developer tools | Docker Compose, PowerShell scripts, `dotnet-ef` and `dotnet-scaffold` as local tools |

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/Cigas.AutoSync.Domain` | Entities (scaffolded), result pattern, errors, constants |
| `src/Cigas.AutoSync.Application` | CQRS commands, queries and handlers (no MediatR), validation, services |
| `src/Cigas.AutoSync.Infrastructure` | EF Core (Npgsql), Staging DB SQL (`Database/Schema`, `Database/Seed`), security, background jobs, health checks |
| `src/Cigas.AutoSync.WebApi` | Minimal API endpoints (`Endpoints/SyncApiEndpoints.cs`, `ConfigManagerEndpoints.cs`, `DashboardEndpoints.cs` including dashboard login), SignalR hub, auth, ProblemDetails, OpenAPI document (Microsoft.AspNetCore.OpenApi) and Scalar UI |
| `src/Cigas.AutoSync.AgentGateway` | Agent Gateway host: TLS command channel (port 8443) and internal API (port 7300) |
| `tests/*.UnitTests` | Unit test projects with empty test classes |

## Local Deployment

There are two ways to run the solution on your own machine:

- **Part A, run from source**: `dotnet run`, used day to day while developing.
- **Part B, host on local IIS**: publish the Web API to IIS and install the Agent Gateway as a Windows service, the same way the servers run it.

Both use the PostgreSQL database in Docker. The project does not build Docker images of its own: Docker only runs the database, from the official `postgres:19-alpine3.25` image that `docker-compose.yml` pulls.

### Prerequisites

- .NET 11 SDK (11.0.100 or later, see `global.json`).
- Docker Desktop (Linux containers).
- Windows PowerShell 5.1 (`powershell`, included in Windows) or PowerShell 7 (`pwsh`). Run every script from the repository root. If Windows blocks a script because of the execution policy, run `powershell -ExecutionPolicy Bypass -File .\scripts\Start-DevDatabase.ps1`.
- For Part B only: Windows with IIS, and the ASP.NET Core 11 Hosting Bundle.

### Part A: run from source

1. **Check the `.env` file.** The repository's `.env` holds the development values (database login, ports, certificates, logging). Change it only if your machine differs, for example another database port. See [Environment settings (.env)](#environment-settings-env).
2. **Restore tools and packages.** Run `dotnet tool restore` (this installs `dotnet-ef` and `dotnet-scaffold` from `dotnet-tools.json`), then `dotnet restore Cigas.AutoSync.slnx`.
3. **Start the database.** Run `./scripts/Start-DevDatabase.ps1`. The first run pulls the `postgres:19-alpine3.25` image and creates the `cigas-staging-db` container and its `staging-db-data` volume. Later runs just start the container.
   - The database is named `stagingdb` (`STAGING_DB_NAME`). PostgreSQL creates it only when the volume is new. If your volume was created with another database name, run `./scripts/Reset-DevDatabase.ps1` instead of steps 4 and 5: it creates `stagingdb` with the tables and development data.
4. **Create the tables.** Run `./scripts/Push-DatabaseSchema.ps1`, which applies the SQL in `src/Cigas.AutoSync.Infrastructure/Database/Schema`. There are no EF Core migrations.
5. **Load development data.** Run `./scripts/Seed-DevelopmentData.ps1` once on a new database, straight after step 4. It adds the first global agent configuration, sample offices, enrolment codes and one dashboard user per role. The API needs that global configuration row before agents can get their configuration. Never run it against a shared or production database.
6. **Build and test.** Run `./scripts/Invoke-Tests.ps1` (`dotnet build` followed by `dotnet test`). The build should report 0 warnings.
7. **Start the Web API.** Run `dotnet run --project src/Cigas.AutoSync.WebApi --launch-profile https`. It listens on https://localhost:7225 and http://localhost:5013.
8. **Start the Agent Gateway** in a second terminal: `dotnet run --project src/Cigas.AutoSync.AgentGateway`. In Development it listens for agents on port 8443 and for Web API calls on port 7300.
9. **Check it works.**
   - Open https://localhost:7225/scalar for the Scalar API reference, which is built from the OpenAPI document at https://localhost:7225/openapi/v1.json (both Development only).
   - Open https://localhost:7225/health: every check, including `agent-gateway`, should be `Healthy`.
   - Sign in at `POST /api/v1/dashboard/auth/login` with a development login.
   - Enrol a test agent at `POST /api/v1/enrol` with a development enrolment code. The first enrolment creates the development agent CA at `.devcerts/cigas-dev-agent-ca.pfx` in the repository root (`AGENT_DEVELOPMENT_CA_PATH`), which the gateway also reads. Logs go to `logs/` in the repository root (`LOG_DIRECTORY`).

`./scripts/Invoke-DevSetup.ps1` runs steps 2 to 5 and the build in one go.

Development logins (from `Database/Seed/003_dev_dashboard_users.sql`): `admin / Admin@12345`, `ops / Ops@12345`, `hocolombo / HeadOffice@12345`, `treasury / Treasury@12345`.
Development enrolment codes: `DEV-ENROL-0001` (HO-COL-001) and `DEV-ENROL-0002` (SO-COL-011), or create one with `./scripts/New-EnrolmentCode.ps1`.

**When to reset or re-seed:** after you change the schema SQL, run `./scripts/Reset-DevDatabase.ps1` and then `./scripts/Scaffold-DbContext.ps1` (see [Database](#database-database-first-with-net-scaffold-no-ef-core-migrations)). Reset again whenever you want a clean database. Seeding on its own is only needed after `Push-DatabaseSchema.ps1 -Recreate`.

### Part B: host on local IIS

The Web API runs in IIS. The Agent Gateway does not: it runs as a Windows service, because IIS recycles and idles app pools, which would drop the agents' open connections.

Both apps go under one folder, `C:\cigas`, with one `.env` file at its top: the Web API in `C:\cigas\api` and the gateway in `C:\cigas\agent-gateway`. Each app finds `C:\cigas\.env` by searching up from its own folder. Relative paths in that file (the agent CA and the logs) then point into `C:\cigas` for both apps, and publishing again never overwrites the settings.

1. **Prepare the database.** Do Part A steps 1 to 5. Stop any `dotnet run` copies of the Web API and gateway, so ports 7225, 7300 and 8443 are free.
2. **Install IIS and the Hosting Bundle.**
   - In Windows Features, turn on *Internet Information Services*, including *Web Management Tools > IIS Management Console* and *World Wide Web Services > Application Development Features > WebSocket Protocol* (SignalR uses WebSockets).
   - Install the **ASP.NET Core 11 Hosting Bundle**, then run `iisreset` (or restart Windows) so IIS loads the ASP.NET Core Module.
3. **Publish the Web API and add the `.env` file.**
   ```powershell
   dotnet publish src/Cigas.AutoSync.WebApi -c Release -o C:\cigas\api -p:EnvironmentName=Development
   Copy-Item .env C:\cigas\.env
   ```
   The published `web.config` uses in-process hosting, and `EnvironmentName=Development` adds `ASPNETCORE_ENVIRONMENT=Development` to it, which turns on the OpenAPI document, the Scalar UI and the development agent CA. The repository's `.env` already has what a local IIS site needs: the Docker database, `gateway-1` at `http://localhost:7300/`, and certificate header forwarding turned off (see [How the Web API reads agent certificates under IIS](#how-the-web-api-reads-agent-certificates-under-iis)). For other environments, see [QA, UAT, Staging, Production deployment](#qa-uat-staging-production-deployment).
4. **Create a self-signed HTTPS certificate** in an elevated PowerShell:
   ```powershell
   $cert = New-SelfSignedCertificate -DnsName localhost -CertStoreLocation Cert:\LocalMachine\My -FriendlyName 'CIGAS AutoSync local'
   ```
   To make browsers trust it, export it and import it into *Local Computer > Trusted Root Certification Authorities*.
5. **Create the app pool** in IIS Manager, named `CigasAutoSync`:
   - .NET CLR version: **No Managed Code**. Pipeline mode: Integrated.
   - Advanced Settings: *Start Mode* = `AlwaysRunning`, *Idle Time-out* = `0` and *Load User Profile* = `True`.
   - The command dispatcher and status rules run as background jobs inside the API, so the pool must not idle out. Load User Profile lets ASP.NET Core keep its Data Protection keys (which protect dashboard sign-in cookies) across app pool recycles.
6. **Create the site.**
   - Physical path: `C:\cigas\api`. App pool: `CigasAutoSync`.
   - Binding: **https**, IP address *All Unassigned*, port **7225**, host name left empty, with the certificate from step 4. Port 7225 matches the `sync_api_url` in the seeded agent configuration.
   - Site *Advanced Settings*: *Preload Enabled* = `True`.
7. **Set SSL Settings** on the site: tick **Require SSL**, and set **Client certificates** to **Accept**. Accept lets agents present their certificate without forcing one on dashboard users.
8. **Give the app pool access.** The app reads `C:\cigas\.env`, writes `C:\cigas\logs`, and creates the development agent CA in `C:\cigas\.devcerts`.
   ```powershell
   New-Item -ItemType Directory C:\cigas\logs, C:\cigas\.devcerts -Force
   icacls C:\cigas\.env /grant "IIS AppPool\CigasAutoSync:R"
   icacls C:\cigas\logs /grant "IIS AppPool\CigasAutoSync:(OI)(CI)M"
   icacls C:\cigas\.devcerts /grant "IIS AppPool\CigasAutoSync:(OI)(CI)M"
   ```
   To keep the CA that Part A already created (and the agents enrolled with it), copy `.devcerts\cigas-dev-agent-ca.pfx` from the repository root into `C:\cigas\.devcerts`.
9. **Trust the agent CA in Windows.** IIS checks the client certificate chain before the app sees it, and rejects certificates from an unknown CA with *403.16*. After the CA exists (copied in step 8, or created by the first enrolment), import it into *Local Computer > Trusted Root Certification Authorities*:
    ```powershell
    $ca = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new('C:\cigas\.devcerts\cigas-dev-agent-ca.pfx')
    [System.IO.File]::WriteAllBytes('C:\cigas\cigas-dev-agent-ca.cer', $ca.Export('Cert'))
    Import-Certificate -FilePath C:\cigas\cigas-dev-agent-ca.cer -CertStoreLocation Cert:\LocalMachine\Root
    ```
10. **If agents connect with TLS 1.3**, have IIS request the client certificate during the handshake. HTTP.sys cannot ask for it afterwards on TLS 1.3. Run `netsh http show sslcert ipport=0.0.0.0:7225` and note the certificate hash and application ID. Then delete the binding and add it again with `clientcertnegotiation=enable`:
    ```powershell
    netsh http delete sslcert ipport=0.0.0.0:7225
    netsh http add sslcert ipport=0.0.0.0:7225 certhash=<hash> appid=<app id> certstorename=MY clientcertnegotiation=enable
    ```
11. **Start the site and check it.** Open https://localhost:7225/health and https://localhost:7225/scalar. The `agent-gateway` check reports `Degraded` until the gateway service is running (steps 12 and 13).
12. **Publish the Agent Gateway:**
    ```powershell
    dotnet publish src/Cigas.AutoSync.AgentGateway -c Release -o C:\cigas\agent-gateway
    ```
    No settings to edit: the gateway reads the same `C:\cigas\.env`, so it trusts the same agent CA and writes its logs to `C:\cigas\logs`, even though a Windows service starts in `C:\Windows\System32`.
13. **Install and start the gateway service** in an elevated PowerShell:
    ```powershell
    sc.exe create "CIGAS Agent Gateway" binPath= "C:\cigas\agent-gateway\Cigas.AutoSync.AgentGateway.exe" start= delayed-auto
    sc.exe start "CIGAS Agent Gateway"
    New-NetFirewallRule -DisplayName 'CIGAS Agent Gateway (agents)' -Direction Inbound -Protocol TCP -LocalPort 8443 -Action Allow
    ```
    The service takes `ASPNETCORE_ENVIRONMENT` and its other settings from `C:\cigas\.env`: agent port 8443, internal port 7300, the development internal API key (the same one the Web API uses) and a self-signed server certificate. The firewall rule is only needed when agents on other machines will connect.
14. **Check end to end.** https://localhost:7225/health should now report every check as `Healthy`. Sign in, enrol a test agent, and connect it to the gateway on port 8443.

**Updating after a code change:** stop the `CigasAutoSync` app pool (IIS locks the DLLs while it runs), run step 3 again and start the pool. The app pool settings, the certificate and the trusted CA stay in place. For the gateway, run `sc.exe stop "CIGAS Agent Gateway"`, run step 12 again, and start the service again. `C:\cigas\.env` is outside the published folders, so it stays as it is.

### How the Web API reads agent certificates under IIS

- **Under IIS**, the Web API runs in-process, the default for the ASP.NET Core Module. IIS handles TLS and passes the agent's client certificate straight to the app, where it appears as `HttpContext.Connection.ClientCertificate`. Client certificates set to *Accept* is what makes IIS ask for one.
- **Under `dotnet run`**, Kestrel handles TLS instead. `AllowClientCertificates()` in `WebApi/DependencyInjection.cs` sets Kestrel to `AllowCertificate` and accepts any chain at the TLS layer, because the agent CA is private. This Kestrel setting does nothing under IIS.
- **Either way**, the certificate authentication handler (`AgentCertificateAuthentication`) then checks the certificate against the CIGAS agent CA, and looks up the agent by thumbprint in `sync.agent_registry`. Revoking an agent means setting its status there to `REVOKED`; there is no revocation list.
- **Header forwarding:** `AGENT_CERTIFICATE_FORWARDING_ENABLED` in `.env` (with header `AGENT_CERTIFICATE_FORWARDING_HEADER`, default `X-ARR-ClientCert`) is for deployments where IIS ARR or a load balancer ends TLS and passes the certificate on in a header. It is off when the value is missing or empty. When that setting is on, the app trusts the header over the TLS connection. So keep it on only behind a proxy that sets the header and removes any copy sent by the caller. On a local IIS site that handles TLS itself, leave it `false`, as the repository's `.env` does.

<!-- Keep in sync: the Scripts and Database sections are also in scripts/README.md. Change both files together. -->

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

## Configuration

Settings that are the same in every environment are in the `SyncApiConfigurations` section of `appsettings.json` (time zone Asia/Colombo, limits, timings, dashboard rules). Settings that change between Development, QA, UAT, Staging and Production are in `.env`.

## Environment settings (.env)

The `.env` file in the repository root holds the values that differ between environments. The committed copy has the development values. QA, UAT, Staging and Production each keep their own copy, with the same names and their own values, on their servers.

- **Who reads it:** the Web API and the Agent Gateway (at startup, from the first `.env` found in their own folder or a parent folder, or at the path in `CIGAS_ENV_FILE`), `docker-compose.yml` (the database container), and the scripts in `scripts/` (the database login).
- **Precedence:** a real environment variable with the same name wins over the file. For example, a value set on the IIS app pool or on the Windows service overrides `.env`, which suits secrets you do not want in a file. Values that are empty in `.env` fall back to `appsettings.json` and the code defaults.
- **Special characters:** put a value that contains `$` in single quotes, for example `'pa$word'`. Otherwise `docker-compose` replaces `$word` with a variable and the database gets a different password from the apps. Quote a value that contains a space followed by `#`.
- **Paths:** relative paths are resolved against the folder that holds `.env`.
- **How it works:** `Infrastructure/Configuration/EnvironmentFile.cs` loads the file into environment variables before the host starts, then maps each value onto the configuration key the app binds. For example, `STAGING_DB_*` becomes `ConnectionStrings:StagingDb`. Other keys pass straight through as environment variables, so `ASPNETCORE_ENVIRONMENT` or any `SyncApiConfigurations__Section__Setting` name can also go in the file.

| Name | Used by | Development | What changes in QA, UAT, Staging and Production |
| --- | --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | API, gateway | `Development` | `QA`, `UAT`, `Staging` or `Production` (turns off the OpenAPI document, Scalar and the development CA) |
| `STAGING_DB_HOST`, `STAGING_DB_PORT`, `STAGING_DB_NAME`, `STAGING_DB_USER`, `STAGING_DB_PASSWORD` | API, gateway, docker-compose, scripts | Docker database, `postgres` / `postgres` | The environment's database server and application login |
| `STAGING_DB_OPTIONS` | API, gateway | `Include Error Detail=true` | Empty, or options such as `SSL Mode=Require` |
| `ALLOWED_HOSTS` | API | `*` | The API's host names, separated by `;` |
| `LOG_MINIMUM_LEVEL`, `LOG_DIRECTORY` | API, gateway | `Debug`, `logs` | `Information`, and the server's log folder |
| `AGENT_CA_CERTIFICATE_PATH`, `AGENT_CA_CERTIFICATE_PASSWORD` | API, gateway | Empty | The CIGAS agent CA (PFX) and its password |
| `AGENT_DEVELOPMENT_CA_ENABLED`, `AGENT_DEVELOPMENT_CA_PATH` | API, gateway | `true`, `.devcerts/cigas-dev-agent-ca.pfx` | `false` |
| `AGENT_CERTIFICATE_FORWARDING_ENABLED`, `AGENT_CERTIFICATE_FORWARDING_HEADER` | API | `false`, `X-ARR-ClientCert` | `true` only behind ARR or a load balancer that sets the header and strips it from incoming requests |
| `AGENT_GATEWAY_NODES` | API | `gateway-1=http://localhost:7300/` | Every gateway node's internal HTTPS URL, separated by `;` |
| `AGENT_GATEWAY_REQUIRE_SERVICE_CERTIFICATE` | API, gateway | `false` | `true` |
| `AGENT_GATEWAY_INTERNAL_API_KEY` | API, gateway | `dev-gateway-key-change-me` | Empty (the service certificate is used instead) |
| `AGENT_GATEWAY_SERVICE_CERTIFICATE_PATH`, `AGENT_GATEWAY_SERVICE_CERTIFICATE_PASSWORD` | API | Empty | The Web API's client certificate for calling the gateway |
| `AGENT_GATEWAY_NODE_NAME` | gateway | `gateway-1` | A unique name per gateway server, listed in `AGENT_GATEWAY_NODES` |
| `AGENT_GATEWAY_AGENT_PORT`, `AGENT_GATEWAY_INTERNAL_PORT` | gateway | `8443`, `7300` | `443`, `7300` |
| `AGENT_GATEWAY_SERVER_CERTIFICATE_PATH`, `AGENT_GATEWAY_SERVER_CERTIFICATE_PASSWORD` | gateway | Empty (self-signed localhost) | The TLS certificate for the agent-facing host name (required) |
| `AGENT_GATEWAY_ALLOWED_SERVICE_THUMBPRINTS` | gateway | Empty | Thumbprints of the Web API service certificates, separated by `,` |

The seeded `sync_api_url` (`https://localhost:7225/`) is also environment specific, but it is data. Outside development, the first value is added [with SQL](#step-5-add-the-first-data) and later changes go through `PUT /api/v1/config/global`, not through `.env`.

## QA, UAT, Staging, Production deployment

Every environment runs the same code. What differs is one `.env` file per server, the certificates, and the first data in the database. Set up each environment in the order below, and repeat it for QA, UAT, Staging and Production. Host names ending in `cigas.example` are placeholders, so replace them with your own.

"Staging" here is the Staging environment. The names that start with `STAGING_DB_` are something else: they point to the CIGAS Staging DB, which every environment has.

### What changes per environment

| File | What to do |
| --- | --- |
| `.env` | **Change it for every environment.** This is the only settings file you must edit. Copy it to `C:\cigas\.env` on each server and set the values in [Step 3](#step-3-fill-in-the-env-file). |
| `appsettings.json` (Web API and gateway) | No change. It holds the limits, timings and dashboard rules that are the same everywhere. |
| `appsettings.<Environment>.json` | Optional. To give one environment a different limit or timing, add for example `appsettings.QA.json` next to `appsettings.json` with only the settings that differ. `.env` wins where both set the same value. A list such as `WorkingDays` is merged item by item, so a shorter list there keeps the last items of `appsettings.json`; to shorten a list, change `appsettings.json` itself. `appsettings.Development.json` is not read outside Development. |
| `Properties/launchSettings.json` | No change. Only `dotnet run` and Visual Studio on a developer machine use it, and it is not published. Its profiles always set `Development`, which wins over `.env`. |
| `web.config` (Web API) | Do not edit it. `dotnet publish -p:EnvironmentName=<Environment>` writes `ASPNETCORE_ENVIRONMENT` into it. |

### Moving from development to another environment

| Item | Development | QA, UAT, Staging and Production |
| --- | --- | --- |
| Environment name | `Development` | `QA`, `UAT`, `Staging` or `Production` |
| Database | PostgreSQL in Docker, `postgres` login | The environment's PostgreSQL server, with a separate application login |
| Schema and first data | `scripts/*.ps1`, which only work with the Docker container | The same SQL files, run with `psql`. Never load `Database/Seed`: its passwords and enrolment codes are public in this repository |
| Agent CA | Created automatically in `.devcerts` | Your own CA file, a different one per environment |
| Gateway certificate | Self-signed `localhost`, created automatically | A server certificate that agents and the Web API trust |
| Web API to gateway | HTTP with a shared key | HTTPS with a service certificate, no shared key |
| Agent port | `8443` | `443` |
| OpenAPI document and Scalar | On | Off |
| Web API address | `https://localhost:7225` | The environment's own host name, on port 443 |

### Step 1: prepare the database

1. Create an empty database and an application login on the environment's PostgreSQL server. Use a different password in every environment.
   ```sql
   CREATE DATABASE stagingdb;
   CREATE ROLE cigas_app LOGIN PASSWORD '<password>';
   ```
2. Apply the schema from the repository root with an administrator login. This runs `001_schemas.sql` and then the table files in foreign key order. It needs `psql` on the PATH.
   ```powershell
   . ./scripts/_Common.ps1
   $schema = Join-Path $DatabaseFolder 'Schema'
   $files = @(Get-ChildItem $schema -Filter *.sql -File) + @(Get-TableFilesInDependencyOrder (Get-ChildItem $schema -Directory | Get-ChildItem -Filter *.sql))
   foreach ($file in $files) {
       psql -h <server> -p 5432 -U <admin login> -d stagingdb -v ON_ERROR_STOP=1 -q -f $file.FullName
       if ($LASTEXITCODE -ne 0) { throw "Failed: $($file.Name)" }
   }
   ```
3. Give the application login its rights. Run this in `stagingdb`, with the same administrator login:
   ```sql
   GRANT USAGE ON SCHEMA sync, cfg, dash, audit TO cigas_app;
   GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA sync, cfg, dash TO cigas_app;
   GRANT SELECT, INSERT ON ALL TABLES IN SCHEMA audit TO cigas_app;
   ```

The schema files use `IF NOT EXISTS`, so running them again adds new tables but does not change existing ones. For a change to an existing table, write an `ALTER` script and test it in QA first. Run the grants again after adding a table.

### Step 2: create the certificates

Each environment needs its own set. Never use a QA certificate in Production, or a development one anywhere else.

| Certificate | Suggested file | What it is for | Who issues it | Where it goes |
| --- | --- | --- | --- | --- |
| Agent CA | `cigas-agent-ca-<env>.pfx` | Signs the certificate each agent gets when it enrols, and checks agents when they connect | You, once per environment (command below) | `C:\cigas\certs` on every Web API and gateway server |
| Gateway server | `cigas-agent-gateway-<env>.pfx` | TLS on the gateway's agent port and internal port | Your organisation's CA or a public CA | `C:\cigas\certs` on every gateway server |
| Web API service | `cigas-sync-api-service-<env>.pfx` | Proves to the gateway that the caller is the Web API | You (command below), or your organisation's CA | `C:\cigas\certs` on every Web API server |
| Web API site | No file setting | HTTPS on the IIS site | Your organisation's CA or a public CA | *Local Computer > Personal* store, chosen in the IIS binding |

1. **Agent CA.** It must be a self-signed RSA root, not an intermediate CA. In an elevated PowerShell (example for QA):
   ```powershell
   New-Item -ItemType Directory C:\cigas\certs -Force
   $password = Read-Host 'PFX password' -AsSecureString
   $ca = New-SelfSignedCertificate -Type Custom -Subject 'CN=CIGAS Agent CA QA, O=GovTech Sri Lanka (Pvt) Ltd' `
       -KeyAlgorithm RSA -KeyLength 4096 -HashAlgorithm SHA256 -KeyExportPolicy Exportable `
       -KeyUsage CertSign, CRLSign -TextExtension '2.5.29.19={critical}{text}ca=1' `
       -NotAfter (Get-Date).AddYears(10) -CertStoreLocation Cert:\LocalMachine\My
   Export-PfxCertificate -Cert $ca -FilePath C:\cigas\certs\cigas-agent-ca-qa.pfx -Password $password
   Export-Certificate -Cert $ca -FilePath C:\cigas\certs\cigas-agent-ca-qa.cer
   Remove-Item "Cert:\LocalMachine\My\$($ca.Thumbprint)" -DeleteKey
   ```
   Keep a backup of the PFX and its password somewhere safe: if you lose or replace this CA, every agent must enrol again.
2. **Web API service certificate** (example for QA):
   ```powershell
   $password = Read-Host 'PFX password' -AsSecureString
   $service = New-SelfSignedCertificate -Type Custom -Subject 'CN=cigas-sync-api-qa' `
       -KeyAlgorithm RSA -KeyLength 2048 -HashAlgorithm SHA256 -KeyExportPolicy Exportable `
       -KeyUsage DigitalSignature -TextExtension '2.5.29.37={text}1.3.6.1.5.5.7.3.2' `
       -NotAfter (Get-Date).AddYears(2) -CertStoreLocation Cert:\LocalMachine\My
   Export-PfxCertificate -Cert $service -FilePath C:\cigas\certs\cigas-sync-api-service-qa.pfx -Password $password
   $service.Thumbprint
   Remove-Item "Cert:\LocalMachine\My\$($service.Thumbprint)" -DeleteKey
   ```
   Note the thumbprint it prints. It goes in `AGENT_GATEWAY_ALLOWED_SERVICE_THUMBPRINTS`.
3. **Gateway server certificate.** Request it with *Server Authentication* and a private key, as a PFX. The gateway uses it on both ports, so its Subject Alternative Names must include the host name agents connect to and the internal host name in `AGENT_GATEWAY_NODES`. The agents' PCs and the Web API servers must both trust its issuer. If an intermediate CA issued it, import that CA into *Local Computer > Intermediate Certification Authorities* on the gateway server.
4. **Web API site certificate.** Request it for the environment's Web API host name and import it on the Web API server.
5. **Trust the agent CA in Windows.** IIS rejects agents with *403.16* until you do this on each Web API server:
   ```powershell
   Import-Certificate -FilePath C:\cigas\certs\cigas-agent-ca-qa.cer -CertStoreLocation Cert:\LocalMachine\Root
   ```
6. **Protect the files.** Copy each PFX only to the servers listed in the table, and do not commit it (`.gitignore` already leaves out `*.pfx`).

### Step 3: fill in the .env file

Copy the repository's `.env` to `C:\cigas\.env` on each server and change these values there. Leave the repository's own copy with its development values. Relative paths start from the folder that holds `.env`, so `certs/cigas-agent-ca-qa.pfx` means `C:\cigas\certs\cigas-agent-ca-qa.pfx`. Settings that are not listed keep their development value.

| Name | QA | UAT | Staging | Production |
| --- | --- | --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `QA` | `UAT` | `Staging` | `Production` |
| `ALLOWED_HOSTS` | `sync-qa.cigas.example` | `sync-uat.cigas.example` | `sync-stg.cigas.example` | `sync.cigas.example` |
| `AGENT_CA_CERTIFICATE_PATH` | `certs/cigas-agent-ca-qa.pfx` | `certs/cigas-agent-ca-uat.pfx` | `certs/cigas-agent-ca-stg.pfx` | `certs/cigas-agent-ca-prod.pfx` |
| `AGENT_GATEWAY_NODES` | `gateway-1=https://agents-qa.cigas.example:7300/` | `gateway-1=https://agents-uat.cigas.example:7300/` | `gateway-1=https://agents-stg.cigas.example:7300/` | `gateway-1=https://agents-1.cigas.example:7300/;gateway-2=https://agents-2.cigas.example:7300/` |
| `AGENT_GATEWAY_SERVICE_CERTIFICATE_PATH` | `certs/cigas-sync-api-service-qa.pfx` | `certs/cigas-sync-api-service-uat.pfx` | `certs/cigas-sync-api-service-stg.pfx` | `certs/cigas-sync-api-service-prod.pfx` |
| `AGENT_GATEWAY_SERVER_CERTIFICATE_PATH` | `certs/cigas-agent-gateway-qa.pfx` | `certs/cigas-agent-gateway-uat.pfx` | `certs/cigas-agent-gateway-stg.pfx` | `certs/cigas-agent-gateway-prod.pfx` |

These follow the same rule in all four environments:

| Name | Value |
| --- | --- |
| `STAGING_DB_HOST`, `STAGING_DB_PORT`, `STAGING_DB_NAME`, `STAGING_DB_USER`, `STAGING_DB_PASSWORD` | The environment's database server and the application login from Step 1 |
| `STAGING_DB_OPTIONS` | Empty, or `SSL Mode=Require` when the database server uses TLS |
| `LOG_MINIMUM_LEVEL` | `Information` |
| `AGENT_CA_CERTIFICATE_PASSWORD`, `AGENT_GATEWAY_SERVICE_CERTIFICATE_PASSWORD`, `AGENT_GATEWAY_SERVER_CERTIFICATE_PASSWORD` | The password of each PFX file |
| `AGENT_DEVELOPMENT_CA_ENABLED` | `false` |
| `AGENT_GATEWAY_REQUIRE_SERVICE_CERTIFICATE` | `true` |
| `AGENT_GATEWAY_INTERNAL_API_KEY` | Empty |
| `AGENT_GATEWAY_NODE_NAME` | On each gateway server, its own name from `AGENT_GATEWAY_NODES` |
| `AGENT_GATEWAY_AGENT_PORT` | `443`. Use another port if the Web API's IIS site already uses 443 on the same server |
| `AGENT_GATEWAY_ALLOWED_SERVICE_THUMBPRINTS` | The service certificate's thumbprint from Step 2 |
| `AGENT_CERTIFICATE_FORWARDING_ENABLED` | `false`, unless a load balancer or IIS ARR ends TLS. See [How the Web API reads agent certificates under IIS](#how-the-web-api-reads-agent-certificates-under-iis) |

### Step 4: publish and install

Follow [Part B](#part-b-host-on-local-iis) on the servers, with these differences:

1. **Skip Part B steps 1, 4 and 9.** Steps 1 and 2 above replace them.
2. **Publish the Web API with the environment's name** (Part B step 3), for example:
   ```powershell
   dotnet publish src/Cigas.AutoSync.WebApi -c Release -o C:\cigas\api -p:EnvironmentName=QA
   ```
   Do not copy the repository's `.env` over the one from Step 3 above. You can publish on a build machine and copy the folder. The servers then need the Hosting Bundle but not the SDK.
3. **Bind the site** (Part B step 6) to port 443 with the site certificate from Step 2 and the environment's host name. Use port 443 in the `netsh` commands of Part B step 10 too.
4. **Give access to the certificates** (Part B step 8). `.devcerts` is not needed:
   ```powershell
   icacls C:\cigas\certs /grant "IIS AppPool\CigasAutoSync:(OI)(CI)R"
   ```
5. **Open the firewall on the gateway servers** (Part B step 13). Open the agent port to the agents, and port 7300 only to the Web API servers.

With more than one Web API server, turn on sticky sessions at the load balancer. Each server keeps its own keys for the dashboard sign-in cookie.

### Step 5: add the first data

An empty database has no agent configuration and no dashboard user, and there is no API to create the first user. Add both once per environment.

1. Create the password hash for the first administrator:
   ```powershell
   $password = Read-Host 'Password for the first administrator'
   $salt = New-Object byte[] 16
   $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
   $random.GetBytes($salt)
   $kdf = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($password, $salt, 100000, [System.Security.Cryptography.HashAlgorithmName]::SHA512)
   $header = [byte[]](1, 0, 0, 0, 2, 0, 1, 134, 160, 0, 0, 0, 16)
   [Convert]::ToBase64String([byte[]]($header + $salt + $kdf.GetBytes(32)))
   ```
2. Run this SQL with the environment's Web API address, your own sync times and the hash:
   ```sql
   INSERT INTO cfg.agent_config
       (version, sync_times, slot_window_seconds, cut_off_time, month_end_cut_off_time, jitter_seconds,
        keepalive_seconds, heartbeat_minutes, sync_api_url, min_agent_version, change_reason, changed_by)
   VALUES (1, ARRAY['11:00', '14:00', '17:00'], 3600, TIME '22:00', TIME '22:00', 900,
           30, 60, 'https://sync-qa.cigas.example/', '1.0.0', 'Initial configuration', 'deployment');

   INSERT INTO dash.dashboard_users (user_name, display_name, password_hash, role)
   VALUES ('<user name>', '<display name>', '<password hash>', 'ADMINISTRATOR');
   ```
   Make later configuration changes through `PUT /api/v1/config/global`, which also sends them to the agents.
3. Add the real offices to `sync.agent_registry`. An office must be there before its agent can enrol. `New-EnrolmentCode.ps1` only works with the Docker database, and in production CIGAS Web issues the enrolment codes.

### Step 6: check the deployment

1. Open `https://<web api host>/health`. Every check should be `Healthy`. If `agent-gateway` is `Degraded`, check the gateway service, port 7300 and that the Web API server trusts the gateway certificate.
2. Open `https://<web api host>/scalar`. It should return 404. If it opens, the environment name is still `Development`.
3. Sign in at `POST /api/v1/dashboard/auth/login` with the first administrator.
4. Enrol one test agent and connect it to the gateway. If IIS answers *403.13*, it could not check revocation for the agent certificate: add `verifyclientcertrevocation=disable` to the `netsh http add sslcert` command in Part B step 10.
5. Look in `C:\cigas\logs` for errors from both apps.

The certificate each agent gets at enrolment is valid for one year (`Enrolment:CertificateValidityDays` in the Web API's `appsettings.json`). There is no automatic renewal, so each office must enrol again with a new code before its certificate expires.

Put the expiry dates of all four certificates in a calendar. To replace one, copy in the new PFX, update `.env` and restart the app pool and the gateway service. For a new service certificate, first add its thumbprint next to the old one, separated by `,`, on the gateway servers.
