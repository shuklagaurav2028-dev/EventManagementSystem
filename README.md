# 🎫 XYZ Events – Event Management System

Full-stack capstone (Wipro COE .NET Full Stack): **ASP.NET Core 10 Web API + EF Core + SQL Server + React (Vite)**,
JWT security, GitHub Actions CI/CD and Azure deployment.

**Problem solved:** XYZ Events Pvt Ltd managed registrations in Excel/e-mail/Teams → duplicate registrations, no seat control,
no secure login/roles, no reports. This system replaces that with a single secured web application.

## ✅ Feature checklist (matches the assignment)

| Requirement | Implemented |
|---|---|
| **Roles** – Super Admin, Event Organiser, Participant | Role-based `[Authorize]` on every endpoint, role-aware UI |
| **Secure login (JWT)** | Register / login, hashed passwords (ASP.NET Identity hasher), 60-min JWT, password reset, profile, rate-limited auth endpoints |
| **Event management** | Create, edit, **publish**, complete, cancel, delete (drafts); search & category filter; organisers manage only their own events |
| **Booking management** | Register (1-5 tickets), cancel, booking history |
| **Capacity control** | Seats counted in SQL, serializable transaction (no overbooking), **automatic waitlist** + promotion when someone cancels or capacity increases |
| **No duplicate registrations** | Unique filtered DB index (EventId + UserId while not cancelled) **and** service check |
| **Reports / dashboard** | KPI cards, seats by category, per-event performance, attendance check-in, CSV export |
| **Extras** | In-app notifications, 24-hour reminder background job, user management for Super Admin, health endpoint |
| **GitHub Actions CI/CD** | `ci.yml` (build + 31 unit tests + frontend lint/build) and `deploy.yml` (tests → build → Azure App Service → smoke test) |
| **Azure deployment** | One App Service hosts API + React build; Azure SQL (free offer) – see `docs/` |

## 🧱 Architecture

```
React (Vite) ──/api──▶ Controllers (thin, HTTP only)
                          │
                          ▼
                       Services  (business rules, return ServiceResult<T>)
                          │
                          ▼
                    AppDbContext (EF Core) ──▶ SQL Server / Azure SQL
```

```
backend/
  EventManagement.API/      Controllers · Services · DTOs · Models · Data · Migrations · BackgroundJobs
  EventManagement.Tests/    xUnit tests (EF Core InMemory)
frontend/                   React + react-router (pages, components, api.js, AuthContext)
.github/workflows/          ci.yml, deploy.yml
docs/                       Project documentation (Word)
```

## ▶ Run locally

Prerequisites: .NET 10 SDK, Node 22+, SQL Server LocalDB (comes with Visual Studio) or any SQL Server.

```bash
# 1. API  (http://localhost:5252)
cd backend/EventManagement.API
dotnet user-secrets set "Jwt:Key" "put-a-long-random-string-of-32+-characters-here"
dotnet user-secrets set "BootstrapAdmin:Email" "admin@xyzevents.com"
dotnet user-secrets set "BootstrapAdmin:Password" "Admin@12345"
dotnet run            # applies EF migrations automatically on start-up

# 2. Frontend (http://localhost:5173) – new terminal
cd frontend
npm install
npm run dev
```

In Development the app also seeds demo data: `organiser@demo.com` and `participant@demo.com` (password `Demo@12345`).
Log in as the admin you configured above for the Super Admin account.

### Tests
```bash
dotnet test backend/EventManagementSystem.sln
```

## 🔐 Roles & permissions

| Action | Participant | Organiser | Super Admin |
|---|:-:|:-:|:-:|
| Browse published events, book / cancel own booking | ✅ | ✅ | ✅ |
| Create / edit / publish / cancel **own** events | – | ✅ | ✅ (any) |
| View participants, check-in, export CSV | – | own events | any |
| Dashboard & reports | – | own events | platform-wide |
| Create users, change roles, activate/deactivate | – | – | ✅ |

## 🌐 Main API endpoints

| Method | Route | Access |
|---|---|---|
| POST | `/api/Auth/register` · `/login` · `/forgot-password` · `/reset-password` | public |
| GET/PUT | `/api/Auth/profile` | logged in |
| GET/POST | `/api/Auth/users`, PUT `/users/{id}/role`, `/users/{id}/status` | Super Admin |
| GET | `/api/Event` (`search`, `category`, `status`, `mine`), `/api/Event/{id}`, `/api/Event/categories` | public |
| POST/PUT/DELETE | `/api/Event`, `/api/Event/{id}` | Organiser / Admin (owner) |
| POST | `/api/Event/{id}/publish` · `/complete` · `/cancel` | Organiser / Admin (owner) |
| POST | `/api/Booking` | logged in |
| GET | `/api/Booking/mine` · `/api/Booking/event/{eventId}` | logged in · owner organiser/admin |
| PUT | `/api/Booking/{id}/cancel` · `/api/Booking/{id}/checkin` | owner · organiser/admin |
| GET | `/api/Reports/summary` · `/events` · `/categories` · `/events/{id}/attendance.csv` | Organiser / Admin |
| GET/PUT | `/api/Notification`, `/unread-count`, `/{id}/read`, `/read-all` | logged in |
| GET | `/health` | public |

## ☁️ Deploy to Azure (summary)

1. Create **Azure SQL** (free offer) + **App Service** (Linux, .NET 10, F1/B1).
2. App Service → *Environment variables*: `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Jwt__Issuer`,
   `Jwt__Audience`, `BootstrapAdmin__Email`, `BootstrapAdmin__Password` (see `.env.example`).
3. GitHub → *Settings → Secrets and variables → Actions*: secret `AZURE_WEBAPP_PUBLISH_PROFILE`
   (download from App Service → *Get publish profile*), variable `AZURE_WEBAPP_NAME`.
4. Push to `main` – the **Deploy to Azure** workflow tests, builds, deploys and smoke-tests `/health`.

Full step-by-step guide: `docs/Capstone_Project_Documentation.docx`.

## 👤 Author
Gaurav Kumar Shukla · LNCT · DotNet Wipro TalentNext Batch 2027 · Mentor: Vivek Dubey
