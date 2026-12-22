# SyncAPIClaude

## Summary
Backend for the CIGAS Auto Syncing Solution (Solution Architecture v3.1), covering:

- **Sync API** (SAD 6.6): enrolment, batch upload, batch status, heartbeat, agent configuration. Agents authenticate with client certificates (mTLS).
- **Configuration Manager API, Agent Gateway and command channel** (SAD 6.9): global and per-office configuration, commands (CONFIG_PUSH, SYNC_NOW, RESYNC, UPDATE_AGENT, PING), broadcast, and a Windows-service gateway that keeps the agents' outbound TLS connection open.
- **Operations dashboard backend** (SAD 6.8): login (local users table), summary, agents list and detail, statistics, actions, audit log, and live updates over SignalR. No UI.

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
   - The database is named `StagingDB` (`STAGING_DB_NAME`). PostgreSQL creates it only when the volume is new. If your volume was created with another database name, run `./scripts/Reset-DevDatabase.ps1` instead of steps 4 and 5: it creates `StagingDB` with the tables and development data.
   - The name has upper case letters, so put it in double quotes in SQL, for example `DROP DATABASE "StagingDB"`. Connection strings need no quotes.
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

**When to reset or re-seed:** after you change the schema SQL, run `./scripts/Reset-DevDatabase.ps1` and then `./scripts/Scaffold-DbContext.ps1` (see [Database](#database-database-first-no-migrations)). Reset again whenever you want a clean database. Seeding on its own is only needed after `Push-DatabaseSchema.ps1 -Recreate`.

### Part B: host on local IIS

The Web API runs in IIS. The Agent Gateway does not: it runs as a Windows service, because IIS recycles and idles app pools, which would drop the agents' open connections (SAD 6.9.7).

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
   The published `web.config` uses in-process hosting, and `EnvironmentName=Development` adds `ASPNETCORE_ENVIRONMENT=Development` to it, which turns on the OpenAPI document, the Scalar UI and the development agent CA. The repository's `.env` already has what a local IIS site needs: the Docker database, `gateway-1` at `http://localhost:7300/`, and certificate header forwarding turned off (see [How the Web API reads agent certificates under IIS](#how-the-web-api-reads-agent-certificates-under-iis)). For QA, UAT or production, copy that environment's `.env` instead and publish with its environment name.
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
- **Either way**, the certificate authentication handler (`AgentCertificateAuthentication`) then checks the certificate against the CIGAS agent CA, and looks up the agent by thumbprint in `sync.agent_registry`.
- **Header forwarding:** `AGENT_CERTIFICATE_FORWARDING_ENABLED` in `.env` (with header `AGENT_CERTIFICATE_FORWARDING_HEADER`, default `X-ARR-ClientCert`) is for deployments where IIS ARR or a load balancer ends TLS and passes the certificate on in a header. When that setting is on, the app trusts the header over the TLS connection. So keep it on only behind a proxy that sets the header and removes any copy sent by the caller. On a local IIS site that handles TLS itself, leave it `false`, as the repository's `.env` does.

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/Cigas.AutoSync.Domain` | Entities (scaffolded), result pattern, errors, constants |
| `src/Cigas.AutoSync.Application` | CQRS commands, queries and handlers (no MediatR), validation, services |
| `src/Cigas.AutoSync.Infrastructure` | EF Core (Npgsql), Staging DB SQL (`Database/Schema`, `Database/Seed`), security, background jobs, health checks |
| `src/Cigas.AutoSync.WebApi` | Minimal API endpoints (`Endpoints/SyncApiEndpoints.cs`, `ConfigManagerEndpoints.cs`, `DashboardEndpoints.cs` including dashboard login), SignalR hub, auth, ProblemDetails, OpenAPI document (Microsoft.AspNetCore.OpenApi) and Scalar UI |
| `src/Cigas.AutoSync.AgentGateway` | Agent Gateway host: TLS command channel (port 8443) and internal API (port 7300) |
| `tests/*.UnitTests` | Unit test projects with empty test classes |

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

Settings that are the same in every environment are in the `SyncApiConfigurations` section of `appsettings.json` (time zone Asia/Colombo, limits, timings, dashboard rules). Settings that change between development, QA, UAT and production are in `.env`.

## Environment settings (.env)

The `.env` file in the repository root holds the values that differ between environments. The committed copy has the development values. QA, UAT and production each keep their own copy, with the same names and their own values, on their servers.

- **Who reads it:** the Web API and the Agent Gateway (at startup, from the first `.env` found in their own folder or a parent folder, or at the path in `CIGAS_ENV_FILE`), `docker-compose.yml` (the database container), and the scripts in `scripts/` (the database login).
- **Precedence:** a real environment variable with the same name wins over the file. For example, a value set on the IIS app pool or on the Windows service overrides `.env`, which suits secrets you do not want in a file. Values that are empty in `.env` fall back to `appsettings.json` and the code defaults.
- **Paths:** relative paths are resolved against the folder that holds `.env`.
- **How it works:** `Infrastructure/Configuration/EnvironmentFile.cs` loads the file into environment variables before the host starts, then maps each value onto the configuration key the app binds. For example, `STAGING_DB_*` becomes `ConnectionStrings:StagingDb`. Other keys pass straight through as environment variables, so `ASPNETCORE_ENVIRONMENT` or any `SyncApiConfigurations__Section__Setting` name can also go in the file.

| Name | Used by | Development | What changes in QA, UAT and production |
| --- | --- | --- | --- |
| `ASPNETCORE_ENVIRONMENT` | API, gateway | `Development` | `QA`, `UAT` or `Production` (turns off the OpenAPI document, Scalar and the development CA) |
| `STAGING_DB_HOST`, `STAGING_DB_PORT`, `STAGING_DB_NAME`, `STAGING_DB_USER`, `STAGING_DB_PASSWORD` | API, gateway, docker-compose, scripts | Docker database, `postgres` / `postgres` | The environment's database server and application login |
| `STAGING_DB_OPTIONS` | API, gateway | `Include Error Detail=true` | Empty, or options such as `SSL Mode=Require` |
| `ALLOWED_HOSTS` | API | `*` | The API's host names, separated by `;` |
| `LOG_MINIMUM_LEVEL`, `LOG_DIRECTORY` | API, gateway | `Debug`, `logs` | `Information`, and the server's log folder |
| `AGENT_CA_CERTIFICATE_PATH`, `AGENT_CA_CERTIFICATE_PASSWORD` | API, gateway | Empty | The CIGAS agent CA (PFX) and its password |
| `AGENT_DEVELOPMENT_CA_ENABLED`, `AGENT_DEVELOPMENT_CA_PATH` | API, gateway | `true`, `.devcerts/cigas-dev-agent-ca.pfx` | `false` |
| `AGENT_CERTIFICATE_FORWARDING_ENABLED`, `AGENT_CERTIFICATE_FORWARDING_HEADER` | API | `false`, `X-ARR-ClientCert` | `true` only behind ARR or a load balancer that sets the header and strips it from incoming requests |
| `AGENT_CERTIFICATE_CHECK_REVOCATION` | API, gateway | `false` | `true` once the CA publishes revocation lists |
| `AGENT_GATEWAY_NODES` | API | `gateway-1=http://localhost:7300/` | Every gateway node's internal HTTPS URL, separated by `;` |
| `AGENT_GATEWAY_REQUIRE_SERVICE_CERTIFICATE` | API, gateway | `false` | `true` |
| `AGENT_GATEWAY_INTERNAL_API_KEY` | API, gateway | `dev-gateway-key-change-me` | Empty (the service certificate is used instead) |
| `AGENT_GATEWAY_SERVICE_CERTIFICATE_PATH`, `AGENT_GATEWAY_SERVICE_CERTIFICATE_PASSWORD` | API | Empty | The Web API's client certificate for calling the gateway |
| `AGENT_GATEWAY_NODE_NAME` | gateway | `gateway-1` | A unique name per gateway server, listed in `AGENT_GATEWAY_NODES` |
| `AGENT_GATEWAY_AGENT_PORT`, `AGENT_GATEWAY_INTERNAL_PORT` | gateway | `8443`, `7300` | `443`, `7300` |
| `AGENT_GATEWAY_SERVER_CERTIFICATE_PATH`, `AGENT_GATEWAY_SERVER_CERTIFICATE_PASSWORD` | gateway | Empty (self-signed localhost) | The TLS certificate for the agent-facing host name (required) |
| `AGENT_GATEWAY_ALLOWED_SERVICE_THUMBPRINTS` | gateway | Empty | Thumbprints of the Web API service certificates, separated by `,` |

The seeded `sync_api_url` (`https://localhost:7225/`) is also environment specific, but it is data. Outside development, it is set through `PUT /api/v1/config/global`, not through `.env`.
