# Deploying Ariel HR

## Option 1 (automatic): GitHub Actions, one MonsterASP site

`.github/workflows/deploy-monsterasp.yml` builds the Angular app, puts it inside the API's `wwwroot`,
publishes the API and uploads it to MonsterASP with Web Deploy. It runs on **every push to `master`**
(so merging a pull request deploys to the live site) and can be started by hand from the **Actions** tab.
Everything is served from `https://ariel-hr.runasp.net`. If your site has another address, change it in
all three places:

- `src/Ariel.HR.HttpApi.Host/appsettings.Production.json` (the `App`, `AuthServer` and `OpenIddict` URLs)
- `angular/src/environments/environment.prod.ts` (`apiUrl`)
- `.github/workflows/deploy-monsterasp.yml` (the URL in the *Smoke test* step; that step never fails the
  run, so a wrong address there goes unnoticed)

The database is created and updated when the site starts (`App:MigrateDatabaseOnStartup` in
`appsettings.Production.json`), so the DbMigrator and remote database access are not needed.

Repository secrets (Settings → Secrets and variables → Actions):

| Secret | Value |
|---|---|
| `WEBSITE_NAME` | MonsterASP site name, e.g. `site118036` |
| `SERVER_COMPUTER_NAME` | Web Deploy server, e.g. `site118036.siteasp.net` |
| `SERVER_USERNAME` / `SERVER_PASSWORD` | Web Deploy login (Deploy → Visual Studio access → Enabled) |
| `DB_CONNECTION_STRING` | The database's **local** connection string, with the password |
| `CERT_PASSPHRASE` | Passphrase of `openiddict.pfx` |
| `OPENIDDICT_PFX_BASE64` | Optional. `openiddict.pfx` as base64 (see section 3); without it a new certificate is made on each deploy and users must log in again |
| `STRING_ENCRYPTION_PASSPHRASE` | Optional but recommended. Never change it after go-live |
| `DEMO_USER_PASSWORD` | Optional but recommended with demo data. Password for the demo employees (becomes `App:DemoUserPassword`); without it they get the public default |

The workflow writes these into `appsettings.secrets.json` in the published files. That file is loaded
after environment variables, so for the connection string, certificate passphrase, string-encryption
passphrase and demo password the GitHub secrets win over anything set in the MonsterASP panel. Other
settings go in the panel: Websites → your site → **Scripting → Environment variables**.

Before the first deploy:

1. Create the website and an MSSQL database on MonsterASP (section 2, steps 1–3; remote access isn't needed).
2. Create `openiddict.pfx` and the passphrases (section 3). `CERT_PASSPHRASE` must be the passphrase
   the `.pfx` was exported with.
3. Add the secrets above, including `DEMO_USER_PASSWORD` if the site seeds demo data (see *Demo data* below).
4. Run the workflow, then open a support ticket so MonsterASP enables HTTPS (free plan; see section 6).
   Login doesn't work until HTTPS is on.

Memory, cold starts, e-mail and troubleshooting (section 10) apply to this option too.

### Demo data

With `App:SeedDemoData` set to `true` (it is, in `appsettings.json` and `appsettings.Production.json`),
the first start creates a tenant named **Ariel** (change it with `App:DemoTenantName`) and fills it with a
demo company called "Ariel Technologies". The HR screens only work inside a tenant, so the data goes there.

- 3 branches, 4 shifts, about 50 holidays (last year, this year and next).
- 9 departments with 19 designations; each designation role has sensible permissions.
- 26 employees with logins, profiles, documents, education, experience and a reporting hierarchy.
- 5 months of attendance, with late arrivals, WFH, half days and absences.
- Leaves (approved, pending, rejected, cancelled), leave balances and regularizations.
- Salary structures, plus 5 payroll runs: 4 paid and the latest one in Draft.
- Performance goals and appraisals, 6 job openings with 14 candidates.
- Expenses, helpdesk tickets, assets and timesheets.

Log in with tenant **Ariel** selected (the "switch tenant" link on the login page):

| Login | Password | Sees |
|---|---|---|
| `vikram.malhotra@arielhr.demo` | `1q2w3E*` | Everything (CEO Vikram Malhotra, with his own attendance, leave and payslips) |
| `admin` | `1q2w3E*` | Everything, as a system account that is not an employee |
| `neha.sharma@arielhr.demo` | `1q2w3E*` | HR Manager, full HR access |
| `arjun.nair@arielhr.demo` | `1q2w3E*` | Engineering Manager, team approvals and reports |
| `karan.singh@arielhr.demo` | `1q2w3E*` | Software Engineer, self-service only |

Every demo employee is `firstname.lastname@arielhr.demo` with the same password.
Those passwords are the public framework default: on a hosted site set the `DEMO_USER_PASSWORD` secret
(`App__DemoUserPassword` for Option 2) before the first start, change the `admin` password after logging in, and see the hardening checklist in the [README](README.md#4-security).
Seeding runs once: if the Ariel tenant already has employees it is skipped. Set `App:SeedDemoData` to
`false` once real data is entered.

To get the certificate as base64 after creating it (section 3):

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("src\Ariel.HR.HttpApi.Host\openiddict.pfx")) | Set-Clipboard
```

## Option 2 (manual): MonsterASP API + Cloudflare Pages

The API (`src/Ariel.HR.HttpApi.Host`) goes to **MonsterASP.NET** (free plan, IIS + SQL Server).
The Angular app (`angular/`) goes to **Cloudflare Pages**.

```
Browser ──> https://<project>.pages.dev      (Cloudflare Pages: static Angular files)
   │
   └──────> https://<site>.runasp.net        (MonsterASP: API + login pages + database)
```

Throughout this guide:

| Placeholder | Example | Where it comes from |
|---|---|---|
| `<site>.runasp.net` | `site12345.runasp.net` | MonsterASP, when you create the website |
| `<project>.pages.dev` | `ariel-hr.pages.dev` | Cloudflare, from the Pages project name |

Both addresses must be written **exactly** (scheme + host, no trailing slash) everywhere below.
Login breaks if one of them is spelled differently in one place.

---

## 1. What you need

- .NET 10 SDK and Node.js 22 (or newer LTS) on your PC.
- A MonsterASP.NET account (free plan) and a Cloudflare account.
- The code pushed to GitHub if you want Cloudflare to build it automatically (step 7, option A).

## 2. Create the website and database on MonsterASP

1. Control Panel → **Websites** → create a website. Note its address `<site>.runasp.net`.
2. Control Panel → **Databases** → create an **MSSQL** database.
3. Open the database → **Users** → **Connection string** next to the user. Copy both:
   - **Local** connection string: used by the website (step 6).
   - **Remote** connection string (server name contains `public`): used from your PC (step 4).
4. In the same place, switch **Remote access** to **Enabled** and use **Test connection**.
   After repeated wrong passwords your IP is blocked for 24 hours, so copy it carefully.
5. Optional, if offered: under **Scripting → ASP.NET / .NET**, choose a **32-bit** application pool.
   In local tests it lowered the API's memory from ~225 MB to ~172 MB (the free plan has 256 MB).

## 3. Create the production secrets (once)

Do **not** reuse the values in `src/Ariel.HR.HttpApi.Host/appsettings.json`: they are in git history.
Keep the three values below in a password manager.

```powershell
# Two random passphrases
[guid]::NewGuid().ToString()   # -> certificate passphrase
[guid]::NewGuid().ToString()   # -> string-encryption passphrase
```

Create the token-signing certificate `openiddict.pfx` (10 years). Run from the repository root:

```powershell
$pass = Read-Host "Certificate passphrase"
$cert = New-SelfSignedCertificate -Subject "CN=Ariel HR OpenIddict" `
  -CertStoreLocation Cert:\CurrentUser\My -KeyAlgorithm RSA -KeyLength 2048 `
  -KeyExportPolicy Exportable -KeyUsage DigitalSignature,KeyEncipherment `
  -NotAfter (Get-Date).AddYears(10)
Export-PfxCertificate -Cert $cert -FilePath src\Ariel.HR.HttpApi.Host\openiddict.pfx `
  -Password (ConvertTo-SecureString $pass -AsPlainText -Force)
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"   # it only needs to live in the file
```

- `openiddict.pfx` is in `.gitignore`. Back it up with the passphrase: if it is lost, everyone has to log in again.
- When the file exists, the build copies it into the publish output (see the `.csproj`).
- The string-encryption passphrase encrypts settings stored in the database (for example the SMTP password).
  **Never change it after go-live**, or those settings can no longer be read.

## 4. Create the database tables (DbMigrator, from your PC)

```powershell
$env:ConnectionStrings__Default = '<Remote connection string from step 2>'
$env:OpenIddict__Applications__HR_App__RootUrl = 'https://<project>.pages.dev'
$env:OpenIddict__Applications__HR_Swagger__RootUrl = 'https://<site>.runasp.net/'
dotnet run --project src\Ariel.HR.DbMigrator -c Release
```

This creates all tables, the `admin` user (password `1q2w3E*`, change it in step 8) and the login clients
for the two addresses. Run it again after every release that adds a migration, and whenever one of the
two addresses changes (it updates the clients in place).

Close this PowerShell window afterwards so the connection string doesn't stay in the session.

## 5. Publish the API

```powershell
dotnet publish src\Ariel.HR.HttpApi.Host -c Release -o publish\api
Test-Path publish\api\openiddict.pfx    # must print True
```

Upload the **contents** of `publish\api` (≈130 MB, ≈280 files) into the site's `wwwroot`, using one of:

- **Web Deploy (Visual Studio):** Control Panel → Websites → your site → **Deploy** → enable WebDeploy →
  **Download publish profile**. In Visual Studio: right-click `Ariel.HR.HttpApi.Host` → Publish →
  Import profile → select the file → Publish.
- **FTPS/SFTP:** Control Panel → **Deploy** → *FTP / SFTP access* card for server, port, login and password.
  Use FTPS or SFTP, not plain FTP. Stop the site first (or upload an `app_offline.htm`) or files that are
  in use can't be replaced.

`publish\` is not committed. Delete it when you're done: it contains the certificate.

## 6. Configure the website (environment variables)

Control Panel → Websites → your site → **Scripting → Environment variables**. Add each, then **Restart application**.

| Name | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Default` | *Local* connection string from step 2 |
| `App__SelfUrl` | `https://<site>.runasp.net` |
| `App__AngularUrl` | `https://<project>.pages.dev` |
| `App__CorsOrigins` | `https://<project>.pages.dev` |
| `App__RedirectAllowedUrls` | `https://<project>.pages.dev` |
| `AuthServer__Authority` | `https://<site>.runasp.net` |
| `AuthServer__CertificatePassPhrase` | certificate passphrase from step 3 |
| `StringEncryption__DefaultPassPhrase` | string-encryption passphrase from step 3 |
| `OpenIddict__Applications__HR_App__RootUrl` | `https://<project>.pages.dev` |
| `OpenIddict__Applications__HR_Swagger__RootUrl` | `https://<site>.runasp.net/` |
| `App__SeedDemoData` | `false`, unless you want the demo company (Option 1, *Demo data*) |

`appsettings.Production.json` is written for Option 1. It migrates and seeds the database every time the
site starts, and seeding rewrites the login clients from the `OpenIddict` settings. Without the two
`OpenIddict__…` rows, each restart points `HR_App` back at `https://ariel-hr.runasp.net`, and login from
Cloudflare fails with the 400 error page.

These override `appsettings.json` and `appsettings.Production.json`, so no secret has to be in a file on
the server or in git. For this option, don't create `appsettings.secrets.json` in
`src/Ariel.HR.HttpApi.Host` or `src/Ariel.HR.DbMigrator`: it would be published, and it is loaded
*after* environment variables, so its values would win. Option 1 writes that file on purpose.

**HTTPS:** on the free plan HTTPS is switched on by MonsterASP support. After the first upload, open a
ticket (Control Panel → Support) asking for HTTPS on `<site>.runasp.net`. Once it works, enable
**HTTPS Redirect** on the HTTPS page. Login does not work over plain HTTP, and that is intended.

Check the API:

| URL | Expected |
|---|---|
| `https://<site>.runasp.net/health-status` | `Healthy` |
| `https://<site>.runasp.net/.well-known/openid-configuration` | JSON whose `issuer` is `https://<site>.runasp.net/` |
| `https://<site>.runasp.net/Account/Login` | the login page |

## 7. Deploy the Angular app to Cloudflare Pages

First set the API address. In `angular/src/environments/environment.prod.ts` change the one line:

```ts
const apiUrl = 'https://<site>.runasp.net';
```

The app's own address is read from the browser at runtime, so nothing else needs to change.

**Option A: build from GitHub (rebuilds on every push).** Commit and push the change, then in Cloudflare:
Workers & Pages → Create → Pages → **Connect to Git** → pick the repository and branch, and set:

| Setting | Value |
|---|---|
| Framework preset | None |
| Root directory | `angular` |
| Build command | `npm run build` |
| Build output directory | `dist/HR/browser` |
| Environment variable (optional) | `NODE_VERSION` = `22` |

`angular/.npmrc` (`legacy-peer-deps=true`) is picked up by npm during the build. Without it the install fails.

**Option B: upload a local build (no Git needed).**

```powershell
cd angular
npm ci
npm run build
npx wrangler pages deploy dist/HR/browser --project-name <project>
```

Or create the project with **Upload assets** and drag the `dist/HR/browser` folder in.

No `_redirects` file is needed. When a project has no top-level `404.html`, Pages answers unknown paths such
as `/identity/users` with `index.html`, and Angular routes them.

If Cloudflare gives the project a different address than you planned, use the real one: update the three
`App__*` URL variables and `OpenIddict__Applications__HR_App__RootUrl` (step 6), then restart the site.

## 8. First login

1. Open `https://<project>.pages.dev`. It redirects to the API's login page.
2. Log in as `admin` / `1q2w3E*`, then **change the password immediately** (user menu → My account).
3. Create tenants under Administration → Tenant management.

New employee accounts also start with the password `1q2w3E*` (`EmployeeConsts.DefaultInitialPassword`).
Ask people to change it at first login, or change that constant before going live.

## 9. Releasing updates

- **API:** `dotnet publish` (step 5) → upload with `app_offline.htm` in place → remove it.
  `openiddict.pfx` must still be in `src/Ariel.HR.HttpApi.Host` when you publish.
- **Database changes:** the site applies new migrations when it starts (`App:MigrateDatabaseOnStartup`).
  You can still run DbMigrator (step 4) first if you'd rather migrate before the upload.
- **Angular:** push (option A) or run the option B commands again.

## 10. Limits and troubleshooting

**Memory (free plan: 256 MB).** The API uses workstation garbage collection (set in the `.csproj`).
Measured locally after a warm-up: ~225 MB private memory (64-bit), ~172 MB (32-bit), compared with ~335 MB under
the default settings. That is close to the limit. If the site keeps restarting or returns 503 under use,
it needs a bigger plan.

**Cold starts.** After an idle period the first request can take 10+ seconds while the API starts.

**E-mail.** The free plan does not include e-mail sending. Password-reset and other e-mails need an external
SMTP service, configured under Administration → Settings → Emailing.

**Custom domain.** On MonsterASP custom domains are a paid feature, so the API stays on `runasp.net`.
You can add a custom domain to the Cloudflare Pages project. Then use it everywhere `<project>.pages.dev`
appears: the three `App__*` URLs and `OpenIddict__Applications__HR_App__RootUrl`.

| Symptom | Likely cause |
|---|---|
| HTTP 500.30 / "failed to start" | Wrong `AuthServer__CertificatePassPhrase`, `openiddict.pfx` missing from `wwwroot`, or a bad connection string. In `web.config` set `stdoutLogEnabled="true"`, restart, and read `wwwroot/Logs/` (also check `Logs/logs.txt`). Set it back to `false` afterwards. |
| Login ends on an error page (`/Error?httpStatusCode=400`) | The app's address doesn't match the `HR_App` RootUrl. Option 1: fix `appsettings.Production.json`. Option 2: fix `OpenIddict__Applications__HR_App__RootUrl` on the site and restart. |
| Browser console: CORS error | `App__CorsOrigins` doesn't exactly match the app's address (`https://`, no trailing slash). |
| App stuck on a blank page after login | `apiUrl` in `environment.prod.ts` is wrong, or the API isn't on HTTPS yet. |
| `Login failed for user` / IP blocked | Wrong database password. After repeated failures the IP is blocked for 24 hours. |

Before inviting real users, consider these existing points in the code:
- The organization read endpoints (`/api/app/organization/...`) don't require login.
- `/health-ui` shows the database health status to anyone.
