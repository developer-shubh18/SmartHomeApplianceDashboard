# 🏠 Smart Home Appliance Enterprise Dashboard

A production-grade, Clean Architecture ASP.NET Core (.NET 10) IoT platform with high-throughput REST Web API, SignalR WebSockets, JWT Authentication & Role-Based Access Control (RBAC), Multi-Tenant Household Data Isolation, Time-Series Telemetry Ingestion, Energy & Cost Analytics ($/kWh), Redis & In-Memory Hybrid Caching, async Dapper & SQL Server integration, and a full NUnit automated test suite (59 tests).

---

## 🛠️ Tech Stack

- **Backend:** ASP.NET Core (.NET 10), C#, Web API, SignalR WebSockets, Async Dapper / ADO.NET
- **Security:** JWT Bearer Authentication, Role-Based Access Control (Admin, HomeOwner, Guest), ASP.NET Core RateLimiter (120 req/min)
- **Multi-Tenancy:** Automated `TenantId` household data isolation
- **Time-Series Telemetry & Analytics:** High-volume time-series storage, composite indices on `(TenantId, ApplianceId, RecordedAt DESC)`, energy calculation in **kWh**, daily/monthly electricity cost estimation ($), and carbon footprint insights (kg CO₂).
- **Caching Layer:** `ICacheService` with Redis support & zero-config in-memory caching with automatic cache invalidation on appliance state mutations.
- **IoT Ingestion:** MQTTnet 4.3 gateway & background IoT device power fluctuation simulator.
- **Database:** MS SQL Server / Azure SQL (with auto-migrating embedded SQL scripts & zero-config In-Memory fallback).
- **Validation & Errors:** FluentValidation, RFC 7807 `ProblemDetails`.
- **Testing:** NUnit 4, Moq, FluentAssertions, `WebApplicationFactory`, SignalR client test harness.
- **Frontend:** Angular (Target) & responsive Bootstrap 5 Razor UI with live WebSockets stream.
- **API Documentation:** Swagger / OpenAPI UI with JWT Authorize support.

---

## 🔑 Pre-Configured Presentation Accounts

Use these accounts to test login and permissions in Swagger UI (`/swagger`) or via `/api/auth/login`:

| Role | Email | Password | Tenant / Scope | Permissions |
| :--- | :--- | :--- | :--- | :--- |
| **Admin** | `admin@smarthome.io` | `Admin@123` | Tenant 1 (Primary Home) | Full CRUD, State Toggle, IoT Simulator Control, Analytics |
| **HomeOwner** | `user@smarthome.io` | `User@123` | Tenant 1 (Primary Home) | View Devices, Add/Edit Devices, Toggle State, Analytics |
| **Guest** | `guest@smarthome.io` | `Guest@123` | Tenant 2 (Demo Studio Home) | Read-Only View on isolated second household |

---

## 🗺️ Scaling Roadmap & Presentation Guides

- **Scaling Roadmap:** [SCALING_ROADMAP.md](SCALING_ROADMAP.md) — 7-phase enterprise expansion plan.
- **Presentation Guide:** [PRESENTATION_GUIDE.md](PRESENTATION_GUIDE.md) — Step-by-step demo script, talking points, and evaluator Q&A.
- **Implementation Walkthrough:** [walkthrough.md](file:///Users/shubh/.gemini/antigravity-ide/brain/2f6f1d23-387f-4854-9e51-48dbb9c576ba/walkthrough.md) — Technical details of completed phases.

---

## 🚀 Getting Started

### 1. Run the Application

```bash
cd /Users/shubh/Desktop/SmartHomeApplianceDashboard
dotnet run --project src/SmartHome.Api/SmartHome.Api.csproj
```

- **Live Web Dashboard:** `https://localhost:<port>/`
- **Swagger OpenAPI:** `https://localhost:<port>/swagger`
- **SignalR Hub:** `https://localhost:<port>/hubs/appliances`
- **Health Probe:** `https://localhost:<port>/health`

### 2. Run the NUnit Test Suite

```bash
dotnet test SmartHome.slnx
```

---

## 🏛️ Clean Architecture Structure

```
SmartHome.slnx
├── src/
│   ├── SmartHome.Domain/          # Pure Entities (Appliance, Room, User, ApplianceAuditLog, DeviceTelemetry), Enums (UserRole, AuditAction)
│   ├── SmartHome.Application/     # DTOs, FluentValidation, Business Logic (ApplianceService, TelemetryService, IAuthService), Interfaces, Caching
│   ├── SmartHome.Infrastructure/  # Async Dapper/SqlClient, Caching (CacheService), JWT Token Service, MQTT Worker, IoT Simulator
│   └── SmartHome.Api/             # REST Web API, Telemetry API, SignalR Hubs, JWT & Rate Limiting Middleware, Swagger UI, Razor UI
└── tests/
    ├── SmartHome.UnitTests/       # NUnit Unit Tests (Services, Validators, Caching, Telemetry, JWT Tokens, MQTT Parser)
    └── SmartHome.IntegrationTests/# WebApplicationFactory API, Telemetry History, Auth & SignalR WebSocket Integration Tests
```

---

## 📡 REST API Endpoints

| Method | Route | Auth / Role | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/login` | Anonymous | Authenticate and obtain JWT Bearer Token |
| `GET` | `/api/auth/me` | Authenticated | Get current user profile and role |
| `GET` | `/health` | Anonymous | Application Health Probe |
| `GET` | `/api/appliances` | Anonymous / Scoped | Get all appliances (scoped by tenant) |
| `GET` | `/api/appliances/{id}` | Anonymous / Scoped | Get appliance by ID |
| `GET` | `/api/appliances/stats` | Anonymous / Scoped | Cached dashboard telemetry stats (active devices, total watts, room breakdown) |
| `POST` | `/api/appliances` | Admin, HomeOwner | Create appliance (validated with FluentValidation) |
| `PUT` | `/api/appliances/{id}` | Admin, HomeOwner | Update appliance details |
| `DELETE` | `/api/appliances/{id}` | Admin Only | Delete appliance |
| `PATCH` | `/api/appliances/{id}/toggle` | Admin, HomeOwner | Toggle appliance power ON/OFF |
| `GET` | `/api/telemetry/history/{id}` | Anonymous / Scoped | Historical power time-series readings (`1h`, `24h`, `7d`, `30d`) |
| `GET` | `/api/telemetry/analytics` | Anonymous / Scoped | Household energy consumption (kWh), cost estimation ($), and peak power |
| `GET` | `/api/simulator` | Anonymous | Inspect IoT Simulator status |
| `POST` | `/api/simulator/start` | Admin, HomeOwner | Start background power simulation |
| `POST` | `/api/simulator/stop` | Admin Only | Stop background power simulation |
