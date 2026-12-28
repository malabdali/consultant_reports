# Reports Portal

An internal web portal for a consultant team that keeps all reports and dashboards in one
place, organized by title: external links shown in an iframe, and uploaded HTML/PDF reports
rendered safely inside the app.

## Tech stack

| Layer | Technology |
|---|---|
| Runtime | .NET 9, ASP.NET Core MVC (Razor views) |
| Data | EF Core 9 + Pomelo MySQL provider → MariaDB |
| Auth | ASP.NET Core Identity, cookie authentication |
| UI | Bootstrap 5 (LTR + RTL), Arabic/English via .resx |
| Logging | Serilog (console + rolling files) |
| Tests | xUnit |

> **Why .NET 9, not 10?** The database is MariaDB. Pomelo, the only EF Core provider with
> official MariaDB support, currently tops out at 9.0.0 (EF Core 9). The solution upgrades to
> .NET 10 as soon as a compatible Pomelo release ships.

## Solution structure

```
ReportsPortal.sln
├── src/ReportsPortal.Core            entities, interfaces, business rules (TitlePermissions)
├── src/ReportsPortal.Infrastructure  EF Core (AppDbContext, migrations), file storage,
│                                     upload validation, iframe/SSRF link checker, audit service
├── src/ReportsPortal.Web             MVC controllers, Razor views, authorization handlers,
│                                     localization resources, static assets
└── tests/ReportsPortal.Tests         xUnit: permissions, upload validation, file access, SSRF rules
```

All database tables are prefixed `rp_` (including the Identity tables and the
`rp_migrations_history` table) so they coexist with any pre-existing tables in the shared
database. The application never drops or alters tables it does not own.

## Configuration

Non-secret settings live in `appsettings.json`:

| Key | Default | Meaning |
|---|---|---|
| `Db:Host` / `Db:Port` / `Db:Database` / `Db:User` | portal DB | MariaDB connection details |
| `Upload:MaxFileSizeMb` | `50` | maximum upload size (also mirrored in Kestrel/IIS limits) |
| `Upload:StoragePath` | `storage/uploads` | upload directory **outside wwwroot** |
| `DataProtection:KeysPath` | `storage/keys` | Data Protection keys (keeps logins valid across restarts) |

### The database password (secret)

The password is **never** stored in `appsettings.json`, logs or source control. It is read
from, in order:

1. the `DB_PASSWORD` environment variable, or
2. the `Db:Password` .NET User Secret (development):

```bash
cd src/ReportsPortal.Web
dotnet user-secrets set "Db:Password" "<the password>"
```

The connection string is assembled with `MySqlConnectionStringBuilder`, so special characters
in the password are handled correctly.

## Installation (development)

```bash
# prerequisites: .NET 9 SDK
dotnet build          # builds with zero warnings
dotnet test           # runs the xUnit suite

# 1. set the DB password (see above), then review and apply the schema:
dotnet ef migrations script -p src/ReportsPortal.Infrastructure -s src/ReportsPortal.Web -o migration-initial.sql
# review migration-initial.sql — it only creates rp_* tables — then apply:
dotnet ef database update -p src/ReportsPortal.Infrastructure -s src/ReportsPortal.Web
# (migrations are never applied automatically at startup)

# 2. create the first admin (no public sign-up exists):
export ADMIN_EMAIL=admin@example.com
export ADMIN_PASSWORD='a-strong-password'
dotnet run --project src/ReportsPortal.Web -- seed-admin

# 3. run
dotnet run --project src/ReportsPortal.Web
```

## Creating the first admin

`dotnet run --project src/ReportsPortal.Web -- seed-admin` creates the `Admin`/`User` roles
and one administrator account from the `ADMIN_EMAIL` and `ADMIN_PASSWORD` environment
variables, then exits. It is idempotent: if the user already exists, nothing changes.
In Docker: `docker compose run --rm -e ADMIN_EMAIL=... -e ADMIN_PASSWORD=... web seed-admin`.

## Deployment — Docker Compose

```bash
# .env file next to docker-compose.yml (not committed):
#   DB_PASSWORD=...
docker compose up -d        # pulls malabdali/consultant-reports:latest from Docker Hub
# or build the image locally instead:
docker compose up -d --build
```

The image does **not** contain the application: at container start the entrypoint pulls
the repository from GitHub (`REPO_URL`, branch `REPO_BRANCH`, default `master`), builds it
with the .NET SDK and runs it. To deploy the latest code just restart the container:
`docker compose restart web` — no image rebuild needed. The checkout and NuGet caches are
kept in the `portal-src` and `portal-nuget` volumes so restart rebuilds are incremental.

The app listens on port 8080. Uploaded files, Data Protection keys and logs live in the
`portal-storage` named volume, so they survive restarts and rebuilds. Terminate TLS in a
reverse proxy (nginx/Traefik/Caddy) in front of the container; the login cookie is
`SameAsRequest`-secure, so it becomes `Secure` automatically under HTTPS.

## Deployment — IIS on Windows Server

1. Install the [.NET 9 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/9.0)
   and restart IIS (`net stop was /y && net start w3svc`).
2. Publish: `dotnet publish src/ReportsPortal.Web -c Release -o C:\inetpub\reportsportal`.
3. Create an IIS site pointing at that folder with an application pool set to
   **No Managed Code**.
4. Set environment variables for the site (Configuration Editor →
   `system.webServer/aspNetCore` → `environmentVariables`, or machine-wide):
   `DB_PASSWORD`, and optionally `Upload__StoragePath`, `DataProtection__KeysPath`
   (point them at a folder the app-pool identity can write to, e.g. `C:\ReportsPortalData`).
5. Give the application pool identity *Modify* rights on the storage folder.
6. The shipped `web.config` already raises the IIS upload limit
   (`maxAllowedContentLength`) to match the 50 MB application limit — change both together.
7. Bind HTTPS with your certificate.

## Security highlights

- No public registration; admins create accounts. Deactivating a user bumps their Identity
  security stamp, ending active sessions within one minute.
- Identity password hashing + lockout (5 attempts / 10 min) + fixed-window rate limiting on
  the login endpoint (10/min/IP).
- Anti-forgery tokens are auto-validated on every state-changing request; cookies are
  HttpOnly, SameSite=Lax, Secure on HTTPS.
- Everything requires login (fallback authorization policy). Title view/edit/delete — and
  every file view/download, including old versions — go through resource-based authorization.
- Uploads: only `.html/.htm/.pdf`, content verified (magic bytes/markup sniffing), 50 MB
  configurable limit enforced in app, Kestrel, form options and IIS. Files are stored
  **outside wwwroot** under random GUID names and served only by an authorized action.
- Uploaded HTML renders in `<iframe sandbox="allow-scripts">` **without**
  `allow-same-origin`, and is served with `Content-Security-Policy: sandbox allow-scripts` —
  scripts (charts) work, but can never touch the user's session or origin.
- Links: only http/https; a server-side `HttpClient` check validates the host (private and
  internal IPs blocked at connect time — redirects and DNS rebinding included — unless an
  admin allow-lists the host) and reads `X-Frame-Options` / CSP `frame-ancestors` to warn
  when a site cannot be embedded.
- Audit log of logins, user management and title changes (admin screen included).

## Backup

Back up three things:

1. **Database** — the `rp_*` tables:
   `mariadb-dump -h <host> -P 30019 -u jmcpUser -p jmcp $(mariadb -h <host> -P 30019 -u jmcpUser -p -N -e "SHOW TABLES LIKE 'rp\_%'" jmcp) > portal-backup.sql`
2. **Uploads + keys** — the storage folder
   (Docker: `docker run --rm -v consultantreports_portal-storage:/s -v $PWD:/b alpine tar czf /b/storage-backup.tgz -C /s .`;
   IIS: copy `C:\ReportsPortalData`).
3. Keep the Data Protection keys folder with the same backup cadence — losing it logs
   everyone out and invalidates password-reset tokens.

Restore = restore the SQL dump, restore the storage folder, start the app.

## Acceptance checklist

- ✅ Admin creates a user; the user logs in.
- ✅ The user adds a link, an HTML file and a PDF; each displays inside the app
  (iframe / sandboxed iframe / PDF.js with paging + zoom).
- ✅ A user cannot open another user's private title or file, even with its direct URL
  (covered by automated tests).
- ✅ Uploaded files persist across application restarts (stored on disk/volume outside the
  app, Data Protection keys persisted).
