# Ariel HR

A complete HR management web app: employee records, attendance, leave, payroll, recruitment,
performance, expenses, helpdesk, assets and reports, with role-based access and multi-tenancy.

| | |
|---|---|
| **Backend** | .NET 10, ABP Framework 10.4 (free modules only), Entity Framework Core, SQL Server |
| **Auth** | OpenIddict (OAuth 2.0 / OpenID Connect), ASP.NET Core Identity |
| **Frontend** | Angular 21, LeptonX Lite theme |
| **Deploy** | GitHub Actions to MonsterASP.NET, see [DEPLOYMENT.md](DEPLOYMENT.md) |

![Dashboard](docs/screenshots/02-dashboard.png)

---

## Contents

1. [Log in and look around](#1-log-in-and-look-around)
2. [Take the tour](#2-take-the-tour)
3. [Run it on your computer](#3-run-it-on-your-computer)
4. [Security](#4-security)
5. [Project layout](#5-project-layout)
6. [Tests and deployment](#6-tests-and-deployment)

---

## 1. Log in and look around

The app is multi-tenant, and **all HR screens live inside a tenant**. A sample company,
*Ariel Technologies*, is created as a tenant called **Ariel** when demo data is switched on
(see [section 3](#3-run-it-on-your-computer)).

**Step 1.** Open the login page and click **switch** next to *Tenant*.
**Step 2.** Type `Ariel` and confirm. The tenant name now shows above the form.
**Step 3.** Sign in with one of the demo accounts below.

![Login page, tenant set to Ariel](docs/screenshots/01-login.png)

### Demo accounts

| Who | Username | Password | What they can do |
|---|---|---|---|
| CEO (Vikram Malhotra) | `vikram.malhotra@arielhr.demo` | `1q2w3E*` | Everything, including Setup, plus his own attendance, leave and payslips |
| System administrator | `admin` | `1q2w3E*` | Everything, but is not an employee: no attendance, leave or payslips of its own. Keep this one private |
| HR Manager (Neha Sharma) | `neha.sharma@arielhr.demo` | `1q2w3E*` | Full HR access: employees, payroll, recruitment, reports |
| Engineering Manager (Arjun Nair) | `arjun.nair@arielhr.demo` | `1q2w3E*` | Approves leave and attendance corrections for the team, team reports |
| Software Engineer (Karan Singh) | `karan.singh@arielhr.demo` | `1q2w3E*` | Self-service only: own attendance, leave, payslips, tickets |

Every demo employee follows the pattern `firstname.lastname@arielhr.demo` with the same password.
Switching between accounts is the best way to see how permissions change the menu.

> [!WARNING]
> **These credentials are for local use and demos only.** The password is the framework default and
> is public. On any site other than your own laptop, change the `admin` password after the first login
> and set your own demo password (or turn demo data off). See the
> [hardening checklist](#hardening-checklist-before-you-share-or-go-live).

---

## 2. Take the tour

Screenshots below are from the demo company. Sign in as **Neha Sharma** (HR) to follow along.

### Dashboard
Pending approvals for your team, your on-time attendance streak, and this week's birthdays and
work anniversaries.

![Dashboard](docs/screenshots/02-dashboard.png)

### Employees
Search and filter every employee, see status (Active, Probation, Notice period, Resigned) and
open a record. Each profile has 12 tabs: personal, address, identity, employment, education,
experience, skills, documents, probation, statutory (PF/ESI), salary and assigned assets.

![Employee list](docs/screenshots/03-employees.png)
![Employee profile](docs/screenshots/03b-employee-profile.png)

### Organization tree
The reporting hierarchy, from the CEO down. Expand a manager to see their team, search for a
person, or jump to *My Department*.

![Organization tree](docs/screenshots/04-org-tree.png)

### Attendance
A monthly calendar showing present, absent, leave, holiday, half-day, work-from-home and weekend
days. Hover over a day for check-in/out times and hours worked. Forgot to punch out? Click the day
to raise a regularization request.

![My attendance](docs/screenshots/05-attendance.png)

### Leave
Employees apply for leave and see their balances. Managers approve or reject from **Inbox → Leave
Requests**, and HR manages balances under **Setup → Leave Balances**.

![Leave requests](docs/screenshots/06-leave-requests.png)
![Leave balances](docs/screenshots/07-leave-balances.png)

### Payroll
Five months of payroll runs are included. Open a run to see every payslip, verify them, and
**Finalize** the latest draft run. Payslips are calculated from attendance (loss-of-pay days) and
the employee's salary structure.

![Payroll runs](docs/screenshots/08-payroll-runs.png)

### Recruitment
Job openings with their candidates and where each one is in the pipeline: Applied, Shortlisted,
Interview, Offered, Hired or Rejected.

![Job openings](docs/screenshots/09-recruitment.png)

### Reports
Attendance summary, late arrivals, early exits, overtime, regularizations and absenteeism trend,
plus leave and payroll reports. Reports can be exported to CSV.

![Attendance report](docs/screenshots/10-reports.png)

### Helpdesk
Employees raise tickets to HR, Finance or Operations. Tickets are assigned, resolved and closed.

![Helpdesk](docs/screenshots/11-helpdesk.png)

### Setup
Departments and their designations, branches, shifts, holidays, leave balances and company assets.

![Departments](docs/screenshots/12-departments.png)
![Assets](docs/screenshots/13-assets.png)

### What an employee sees
Sign in as **Karan Singh** and the menu shrinks to self-service: *Me* (attendance, leave, payslips),
*Inbox*, *Helpdesk* and the org tree. There is no access to anyone else's data or to payroll
administration.

![Employee home](docs/screenshots/15-employee-home.png)
![Employee payslips](docs/screenshots/14-employee-payslip.png)

### Things to try

- As **Arjun Nair**: open *Inbox → Leave Requests* and approve or reject a pending request.
- As **Karan Singh**: apply for leave, then switch to Arjun to approve it.
- As **Neha Sharma**: open *Payroll → Payroll Runs* and finalize the draft run, then open the
  *Reports* menu.
- As **Neha Sharma**: add a new employee. They get a login automatically and an invitation email
  (if email is configured).

---

## 3. Run it on your computer

### You need

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org) and npm
- SQL Server: **LocalDB** (comes with Visual Studio on Windows) or **Docker**:

  ```bash
  docker run -d --name ariel-sql -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=Your_Str0ng_Passw0rd' -p 14333:1433 mcr.microsoft.com/mssql/server:2022-latest
  ```

### 1. Create the database and the demo company

Run this **from inside the DbMigrator folder** (it reads its `appsettings.json` from the current directory).
It creates the tables, the OpenIddict clients, the `admin` user and, with `App__SeedDemoData`, the demo company.

```bash
cd src/Ariel.HR.DbMigrator
App__SeedDemoData=true dotnet run
```

Using Docker SQL Server (or any non-LocalDB server), also pass the connection string:

```bash
ConnectionStrings__Default='Server=localhost,14333;Database=HR;User Id=sa;Password=Your_Str0ng_Passw0rd;TrustServerCertificate=true' \
App__SeedDemoData=true dotnet run
```

<details>
<summary>PowerShell</summary>

```powershell
cd src\Ariel.HR.DbMigrator
$env:App__SeedDemoData = "true"
# only for non-LocalDB servers:
$env:ConnectionStrings__Default = "Server=localhost,14333;Database=HR;User Id=sa;Password=Your_Str0ng_Passw0rd;TrustServerCertificate=true"
dotnet run
```
</details>

The tool prints `Demo data: done.` and exits. Without `App__SeedDemoData=true` you get an empty
system with only the `admin` user.

### 2. Start the API

```bash
cd src/Ariel.HR.HttpApi.Host
dotnet dev-certs https --trust      # once, so the browser trusts https://localhost:44338
dotnet run
```

If you used a non-LocalDB database, set the same `ConnectionStrings__Default` variable first.
The API is now at <https://localhost:44338> (Swagger UI at `/swagger`, Development only).

### 3. Start the web app

```bash
cd angular
npm install
npm start
```

Open <http://localhost:4200>, switch the tenant to **Ariel** and sign in
(see [section 1](#1-log-in-and-look-around)).

In Development the login page pre-fills `admin` and shows the default password as a hint.
That helper is not included in production.

### Configuration reference

| Setting | Where | Meaning |
|---|---|---|
| `ConnectionStrings:Default` | Host and DbMigrator | SQL Server connection |
| `App:SeedDemoData` | Host and DbMigrator | `true` creates the demo tenant and company once |
| `App:DemoTenantName` | same | Name of the demo tenant (default `Ariel`) |
| `App:DemoUserPassword` | same | Password of the demo employees (default is the public framework one). On an existing site that still has the CEO linked to `admin`, setting it also creates the separate CEO login |
| `App:MigrateDatabaseOnStartup` | Host | Migrate and seed when the site starts (used in production) |
| `App:EnableSwagger` | Host | Expose Swagger outside Development (default off) |

Any setting can be given as an environment variable using `__` for `:` (for example `App__SeedDemoData`).

---

## 4. Security

### What is built in

| Area | How it is protected |
|---|---|
| **Sign-in** | OAuth 2.0 / OpenID Connect through OpenIddict. The web app uses the authorization-code flow with PKCE (no secret in the browser). The token endpoint refuses plain HTTP. |
| **Passwords** | At least 6 characters with an uppercase letter, a lowercase letter, a digit and a symbol. Passwords are stored hashed (ASP.NET Core Identity). |
| **Brute force** | An account is locked after 5 failed sign-ins. |
| **Registration** | Public self-registration is **off**. Accounts are created by HR when an employee is added. |
| **Authorization** | Every API endpoint requires a named permission (`ArielHR.*`) that is checked on the server, not only hidden in the menu. Permissions are granted per role (designation). |
| **Data scoping** | Employees only see their own attendance, leave and payslips. Leave and attendance-correction approvals are limited to the approver's reporting chain. |
| **Tenant isolation** | All data carries a tenant id and is filtered automatically, so one tenant cannot read another's rows. |
| **Browser headers** | `X-Content-Type-Options`, `X-Frame-Options`, `X-XSS-Protection` on every response. |
| **API surface** | Swagger is **off** outside Development unless `App:EnableSwagger` is set. Development-only helpers (login pre-fill, developer error page) are not served in production. |
| **Production logging** | `DisablePII` is on and error details are hidden from users. |
| **Auditing** | ABP audit logging records who called what. |
| **Secrets** | `appsettings.secrets.json` and `openiddict.pfx` are git-ignored. The deploy workflow writes them from GitHub Actions secrets. |

### Hardening checklist before you share or go live

Do these on **every hosted site**. The repository is public, so the framework default
password `1q2w3E*` is known to everyone.

- [ ] **Change the `admin` password** immediately (both the host `admin` and the tenant `admin`).
  Hand out the CEO login (`vikram.malhotra@arielhr.demo`) for demos, not `admin`.
- [ ] **Demo data:** set `App__DemoUserPassword` to your own value *before the first start* (on the
  deployed site, add the `DEMO_USER_PASSWORD` GitHub secret), or set `App:SeedDemoData` to `false`. If demo accounts already exist with the default password,
  change or deactivate them (*Recruitment → Employees*, deactivate, or reset the passwords).
- [ ] **Signing certificate:** keep `CERT_PASSPHRASE` and `OPENIDDICT_PFX_BASE64` as GitHub secrets only.
  Never commit `openiddict.pfx`.
- [ ] **Encryption passphrase:** set the `STRING_ENCRYPTION_PASSPHRASE` secret. If you skip it,
  the example value from `appsettings.json` (which is public) is used. Set it once and never change it.
- [ ] **HTTPS only:** in the MonsterASP panel, turn the HTTPS redirect **on**.
- [ ] **CORS / redirect URLs:** keep `App:CorsOrigins` and `App:RedirectAllowedUrls` limited to your own address
  (the production settings already are).
- [ ] **Leave `App:EnableSwagger` unset.**
- [ ] **Least privilege:** give people the narrowest designation they need and deactivate leavers promptly.
- [ ] **Backups:** enable database backups at your host.

### Known limits

- New employees receive a shared initial password by email (`EmployeeConsts.DefaultInitialPassword`)
  and are not forced to change it at first login. Ask people to change it straight away, or give each
  one a unique value when you create them.
- There is no two-factor authentication configured by default.
- The free hosting plan has no web application firewall or rate limiting beyond the account lockout.

### Reporting a vulnerability

Please do not open a public issue. Contact the repository owner privately through GitHub.

---

## 5. Project layout

```
src/
  Ariel.HR.Domain.Shared        enums, constants, localization
  Ariel.HR.Domain               entities, seeding (including the demo company)
  Ariel.HR.EntityFrameworkCore  DbContext and migrations
  Ariel.HR.Application(.Contracts)  application services and DTOs (the business logic)
  Ariel.HR.HttpApi(.Host)       REST API, authentication, hosts the built web app in production
  Ariel.HR.DbMigrator           console tool: migrate and seed the database
angular/                        the web app (Angular)
test/                           automated tests
docs/screenshots/               images used in this README
```

Modules: Employees, Attendance, Leaves, Payroll, Recruitment, Performance, Expenses, Timesheets,
Helpdesk, Assets, Holidays, Shifts, Branches, Organization (departments and designations), Reports.

---

## 6. Tests and deployment

```bash
dotnet test test/Ariel.HR.EntityFrameworkCore.Tests
```

Pushing to `master` builds the web app and the API and deploys them to MonsterASP.NET.
Setup, required secrets and troubleshooting are in [DEPLOYMENT.md](DEPLOYMENT.md).
