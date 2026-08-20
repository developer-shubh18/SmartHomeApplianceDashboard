# 🚀 Smart Home Appliance Dashboard: Enterprise Scaling Roadmap

This document outlines a production-grade, phase-by-phase architectural roadmap to scale the **Smart Home Appliance Dashboard** from a monolithic proof-of-concept into a high-throughput, cloud-native, real-time IoT smart home platform built on **ASP.NET Core (.NET 10)**, **Angular (v19+)**, and **SQL Database (MS SQL Server / Azure SQL)**.

---

## 📌 Executive Summary & Architectural Evaluation

### Current State (Baseline POC)
- **Architecture:** Monolithic ASP.NET Core (.NET 10) combining Razor MVC and Web API.
- **Frontend:** Server-rendered Razor views with basic JavaScript and inline Chart.js.
- **Data Access:** Synchronous ADO.NET (`SqlCommand.ExecuteReader()`, `ExecuteNonQuery()`) blocking thread pool threads under concurrency.
- **Database:** Single relational MS SQL Server database with simple initial schema (`Rooms`, `Appliances`, unpopulated `ApplianceAuditLog`).
- **Telemetry & State:** Polling/manual reload; no real-time push mechanism; no historical telemetry storage.
- **Security:** No authentication, authorization, API security, or multi-tenant isolation.
- **Connectivity:** No IoT broker protocols (MQTT, WebSockets, CoAP, Matter).
- **Observability & DevOps:** Standard console logging, no containerization, no CI/CD, no automated test suite.

### Target State (Enterprise IoT Platform)
- **Architecture:** Clean Architecture / Modular Monolith transitioning to Event-Driven Microservices.
- **Frontend:** Decoupled modern **Angular (v19+) SPA** with Angular Signals, RxJS, and real-time WebSocket state management.
- **Database Tier:** **MS SQL Server / Azure SQL** with Clustered Columnstore Indexes, Table Partitioning, Temporal Tables, and **Redis** for distributed caching.
- **Scale Target:** 100,000+ connected concurrent devices, sub-50ms telemetry ingestion latency, 99.99% uptime.
- **Communication:** Bi-directional real-time communication via MQTT + SignalR WebSockets.
- **Intelligence:** Automated rule execution engine, predictive energy analytics, peak-tariff cost optimization.
- **Deployment:** Cloud-native Kubernetes deployment with GitOps CI/CD, OpenTelemetry, and distributed tracing.

```mermaid
flowchart TB
    subgraph IoT_Edge["IoT Devices & Edge Layer"]
        D1["Smart Meters / Plugs\n(MQTT)"]
        D2["HVAC & Appliances\n(Matter / Zigbee)"]
        D3["Angular Web Client / Mobile\n(WebSockets / HTTPS)"]
    end

    subgraph Ingestion["Ingestion & Gateway"]
        EMQX["MQTT Broker\n(EMQX / Mosquitto)"]
        Gateway["API Gateway / YARP\n(Auth, Rate Limiting, SSL)"]
    end

    subgraph Application["Core Application Services"]
        Worker["Telemetry Ingestion Worker\n(MassTransit / Kafka / RabbitMQ)"]
        APIService["Smart Home Core API\n(ASP.NET Core / Clean Architecture)"]
        RealtimeHub["SignalR Realtime Hub\n(Device State Stream)"]
        RuleEngine["Automation & Rule Engine\n(Quartz / Hangfire)"]
        AnalyticsEngine["AI & Energy Analytics\n(ML.NET / Anomaly Detection)"]
    end

    subgraph Storage["SQL & Cache Persistence Layer"]
        SQL[("MS SQL Server / Azure SQL\n• Clustered Columnstore (Telemetry)\n• Partitioned Tables by Date\n• Temporal Tables (Audit)\n• Relational (Users, Config)")]
        Redis[("Redis Cache & Pub/Sub\n(Device State, Locks, SignalR Backplane)")]
    end

    subgraph Observability["DevOps & Observability"]
        OTel["OpenTelemetry Collector"]
        Prom["Prometheus & Grafana"]
        Loki["Serilog & Loki / Seq"]
    end

    D1 --> EMQX
    D2 --> EMQX
    D3 --> Gateway
    EMQX --> Worker
    Gateway --> APIService
    Gateway --> RealtimeHub
    Worker --> SQL
    Worker --> Redis
    Worker --> RealtimeHub
    APIService --> SQL
    APIService --> Redis
    RuleEngine --> Redis
    RuleEngine --> RealtimeHub
    AnalyticsEngine --> SQL
    APIService -.-> OTel
    Worker -.-> OTel
    OTel --> Prom
    OTel --> Loki
```

---

## 🗺️ Phase-by-Phase Roadmap

```mermaid
gantt
    title Scaling Roadmap Milestones
    dateFormat  YYYY-MM-DD
    section Phase 1: Core Foundation
    Async ADO.NET / Dapper & Clean Architecture :p1_1, 2026-09-01, 14d
    Validation, DTOs & Error Handling          :p1_2, after p1_1, 7d
    NUnit & Testcontainers SQL Server Suite    :p1_3, after p1_2, 7d
    section Phase 2: Real-Time & IoT
    SignalR WebSocket Hubs                    :p2_1, after p1_3, 10d
    MQTT Ingestion Pipeline & Simulator       :p2_2, after p2_1, 14d
    section Phase 3: Security & Multi-Tenancy
    JWT Auth, OAuth2/OIDC & RBAC              :p3_1, after p2_2, 10d
    Multi-Tenant SQL Row-Level Security       :p3_2, after p3_1, 10d
    section Phase 4: SQL Scale & Caching
    Redis Caching & Distributed Locks         :p4_1, after p3_2, 7d
    SQL Columnstore Indexes & Partitioning    :p4_2, after p4_1, 14d
    RabbitMQ / SqlBulkCopy Ingestion Pipeline :p4_3, after p4_2, 10d
    section Phase 5: Automation & AI
    Automation Rule Engine (Hangfire)         :p5_1, after p4_3, 14d
    Energy Analytics & Cost Predictor         :p5_2, after p5_1, 14d
    section Phase 6: Angular SPA & Mobile
    Angular 19+ Modern SPA Frontend           :p6_1, after p5_2, 21d
    Mobile App (Flutter / Capacitor)          :p6_2, after p6_1, 21d
    section Phase 7: Cloud & DevOps
    Docker, K8s, Helm & CI/CD Pipelines       :p7_1, after p6_2, 14d
    OpenTelemetry, Prometheus & Grafana       :p7_2, after p7_1, 10d
```

---

## 📑 Phase Breakdown Details

### 🏗️ Phase 1: Architectural Foundation & Code Hardening
> **Goal:** Eliminate synchronous thread-blocking bottlenecks, establish clean separation of concerns, and achieve >80% automated test coverage with MS SQL Server.

#### 1.1 Asynchronous Data Access & Modern SQL ORM / Micro-ORM
- **Async Execution:** Migrate all synchronous ADO.NET calls (`ExecuteReader`, `ExecuteNonQuery`) to non-blocking async calls (`ExecuteReaderAsync(cancellationToken)`, `ExecuteScalarAsync(cancellationToken)`).
- **Data Access Strategy:**
  - Option A: **Dapper** with parameterized SQL queries for high-throughput, low-allocation database interactions.
  - Option B: **EF Core 10** with compiled queries and connection pooling (`AddDbContextPool<ApplianceDbContext>`).
- **Database Migrations:** Implement automated schema versioning with **DbUp** or **FluentMigrator** executing against SQL Server (replacing manual schema execution).

#### 1.2 Clean Architecture Restructuring
Split the monolithic project into enterprise layers:
```
src/
├── SmartHome.Domain/           # Entities, Value Objects, Domain Events, Enums
├── SmartHome.Application/      # CQRS Handlers (MediatR), DTOs, FluentValidators, Interfaces
├── SmartHome.Infrastructure/   # SQL Server Repositories, Dapper/EF Core, Redis, MQTT
├── SmartHome.Api/              # Controllers, Minimal APIs, Middleware, Filters
└── SmartHome.Realtime/         # SignalR Hubs, WebSockets Handlers
tests/
├── SmartHome.UnitTests/        # NUnit, FluentAssertions, Moq
└── SmartHome.IntegrationTests/ # WebApplicationFactory, Testcontainers (MS SQL Server & Redis)
```

#### 1.3 Request Validation & Resilient Error Handling
- Use **FluentValidation** pipeline behaviors in MediatR to validate incoming commands/queries.
- Implement standard **RFC 7807 ProblemDetails** global exception handling middleware.
- Enforce parameterized T-SQL queries and strict input typing to eliminate SQL injection vulnerabilities.

#### 1.4 Automated Testing & Verification
- Unit test domain logic and services with **NUnit** and **Moq**.
- Spin up real disposable SQL Server 2022 containers during integration tests using **Testcontainers.NET**.
- Establish CI-enforced code coverage gates (minimum 80% branch coverage).

---

### ⚡ Phase 2: Real-time Communication & IoT Gateway Integration
> **Goal:** Support sub-second bi-directional device communication, real-time power updates, and device simulation.

#### 2.1 SignalR Real-Time Telemetry Hub
- Build `DeviceHub` with streaming endpoints (`/hubs/devices`).
- Push state changes (`ApplianceToggled`, `PowerSpikeDetected`, `DeviceDisconnected`) directly to connected Angular clients without page reloads.
- Implement SignalR backplane using Redis (`AddStackExchangeRedis`) to allow horizontal scaling across multiple web instances.

#### 2.2 IoT Protocol Gateway (MQTT / WebSockets)
- Deploy an MQTT broker (e.g., **EMQX** or **Eclipse Mosquitto**).
- Integrate **MQTTnet** in ASP.NET Core as a hosted background service (`BackgroundService`) listening to telemetry topics:
  - `home/{homeId}/device/{deviceId}/telemetry` (Power, Voltage, Current, Frequency, Temperature)
  - `home/{homeId}/device/{deviceId}/state` (ON/OFF, Health, FirmwareVersion)
  - `home/{homeId}/device/{deviceId}/command` (Remote control actions)

#### 2.3 Hardware & Simulator Integration
- Provide an ESP32 / Arduino C++ reference firmware client and a high-load C# device simulator capable of simulating 10,000+ concurrent reporting appliances for stress testing.
- Add protocol adapters for **Matter**, **Zigbee2MQTT**, and **Home Assistant** integration via REST/WebSocket bridges.

---

### 🛡️ Phase 3: Security, Multi-Tenancy & Identity Management
> **Goal:** Enterprise-grade security, identity federation, and isolated data tenancy for multi-user households.

#### 3.1 Authentication & Authorization
- Implement **OAuth 2.0 / OpenID Connect (OIDC)** using **ASP.NET Core Identity**, **Keycloak**, or **Azure AD B2C**.
- JWT bearer tokens for Web API and Angular clients with refresh token rotation.
- Fine-grained **Role-Based & Policy-Based Authorization (RBAC)**:
  - `SuperAdmin`: System-wide telemetry & tenant management.
  - `HomeOwner`: Manage home devices, invite members, view analytics, configure automation.
  - `Resident`: Control allowed room appliances.
  - `Guest`: Time-limited, room-scoped access.
  - `Device`: Machine-to-Machine (mTLS or API Key with HMAC signatures).

#### 3.2 Multi-Tenant SQL Isolation & Row-Level Security
- Model tenant isolation (`TenantId` / `HomeId`) across all SQL database tables.
- Implement **SQL Server Row-Level Security (RLS)** via Security Predicates & `SESSION_CONTEXT('TenantId')` to guarantee 100% database-level tenant isolation:
  ```sql
  CREATE FUNCTION Security.fn_TenantSecurityPredicate(@TenantId INT)
  RETURNS TABLE WITH SCHEMABINDING AS
  RETURN SELECT 1 AS fn_result
  WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS INT);
  ```

#### 3.3 API Rate Limiting & Defense in Depth
- Integrate **ASP.NET Core RateLimiter** (sliding window / token bucket algorithm).
- Implement device command validation (rate-limit physical relay toggles to prevent hardware wear and electrical hazards).
- Secure sensitive connection strings and secrets using **Azure Key Vault** or **HashiCorp Vault**.

---

### 📈 Phase 4: SQL Database Scalability, Caching & Time-Series Telemetry
> **Goal:** Ingest millions of telemetry data points per day in MS SQL Server without degrading query response times.

#### 4.1 Distributed Caching Layer (Redis)
- **Device State Cache:** Store instantaneous ON/OFF state, latest wattage, and heartbeat timestamp in Redis Hashes for $O(1)$ sub-millisecond retrieval.
- **Distributed Locks:** Use RedLock (`StackExchange.Redis`) to prevent race conditions during concurrent appliance commands.
- **Cache-Aside Pattern:** Cache frequently queried room hierarchies and user permissions.

#### 4.2 SQL Server High-Throughput Time-Series Optimization
- **Clustered Columnstore Indexes:** Apply Columnstore indexing on high-volume telemetry tables for 10x-50x data compression and lightning-fast aggregate analytics (SUM, AVG):
  ```sql
  CREATE TABLE DeviceTelemetry (
      Id BIGINT IDENTITY(1,1) NOT NULL,
      DeviceId INT NOT NULL,
      Watts INT NOT NULL,
      Voltage DECIMAL(5,2),
      RecordedAt DATETIME2 NOT NULL
  );
  CREATE CLUSTERED COLUMNSTORE INDEX CCI_DeviceTelemetry ON DeviceTelemetry;
  ```
- **Table Partitioning:** Partition `DeviceTelemetry` by `RecordedAt` on monthly/weekly boundaries for efficient historical pruning (sliding window partition switching).
- **SQL Temporal Tables (System-Versioned):** Track full audit history of appliance state changes with built-in temporal versioning:
  ```sql
  ALTER TABLE Appliances ADD
      SysStartTime DATETIME2 GENERATED ALWAYS AS ROW START HIDDEN,
      SysEndTime   DATETIME2 GENERATED ALWAYS AS ROW END HIDDEN,
      PERIOD FOR SYSTEM_TIME (SysStartTime, SysEndTime);
  ALTER TABLE Appliances SET (SYSTEM_VERSIONING = ON (HISTORY_TABLE = dbo.ApplianceHistory));
  ```
- **High-Speed Batch Ingestion:** Ingest telemetry using `SqlBulkCopy` or Table-Valued Parameters (TVP) to insert 5,000+ readings/sec with minimal transaction log overhead.

#### 4.3 Asynchronous Event Bus (RabbitMQ / Apache Kafka)
- Decouple telemetry ingestion from database persistence using **MassTransit** over **RabbitMQ** or **Apache Kafka**.
- Consumers batch incoming telemetry buffer and trigger bulk inserts into SQL Server.

---

### 🧠 Phase 5: Automation Engine, Smart Scheduling & AI Analytics
> **Goal:** Autonomous home optimization, scheduled routines, and machine-learning-driven energy intelligence.

#### 5.1 Automation & Rule Engine
- **Trigger-Action Framework:**
  - *Trigger:* Schedule (Cron), Sensor Value (Temperature > 25°C, Power > 2000W), Device State Change, Geofence / Presence.
  - *Conditions:* Time of day, Active Tariff Zone, Home Mode (Away, Sleep, Home).
  - *Actions:* Toggle appliance, Set temperature, Send push notification, Run custom webhook.
- Implement reliable background scheduling using **Quartz.NET** or **Hangfire Pro**.

#### 5.2 Energy Tariff & Cost Optimization
- Calculate energy costs based on dynamic Time-of-Use (ToU) utility tariff schedules (Peak vs. Off-Peak).
- Recommend scheduling heavy loads (Washing Machines, EV Chargers, Water Heaters) during low-tariff hours.

#### 5.3 AI/ML Anomaly Detection & Predictive Insights
- **Predictive Maintenance:** Detect anomalous power consumption signatures (e.g., failing refrigerator compressor cycle or leaking HVAC insulation) using **ML.NET**.
- **Usage Forecasting:** Predict monthly electrical bills and carbon footprint using time-series forecasting algorithms (ARIMA / FastTree).

---

### 🎨 Phase 6: Modern Angular SPA & Mobile Experience
> **Goal:** State-of-the-art, lightning-fast, reactive user experience on web (Angular 19+) and mobile.

#### 6.1 Modern Angular SPA Frontend (Angular 19+)
- Decouple the UI completely into a standalone **Angular 19+** Single Page Application.
- **Architecture & Tech Stack:**
  - **Standalone Components & Signals:** Modern reactivity model with `signal()`, `computed()`, and `effect()`.
  - **RxJS State Streams:** Seamless streaming of real-time SignalR WebSocket events directly into component signals.
  - **Styling & UI Kit:** **Angular Material** / **PrimeNG** combined with **Tailwind CSS** for sleek dark/light glassmorphic UI.
  - **Real-Time Data Visualization:** **Chart.js** via `ng2-charts` or **Apache ECharts** for streaming live wattage charts and room power breakdowns.
  - **Interactive 2D/3D Room Floor Plan:** Canvas / Three.js component embedded in Angular allowing visual tapping on appliances on an interactive house map.
  - **PWA & Offline Support:** `@angular/pwa` service workers for offline caching and push notifications.

#### 6.2 Cross-Platform Mobile Application
- Mobile app built with **Flutter** or **Capacitor (wrapping the Angular SPA)**.
- Features: Push notifications (Firebase Cloud Messaging), Bluetooth LE provisioning for new devices, iOS/Android home screen glance widgets.

---

### ☁️ Phase 7: DevOps, Cloud Infrastructure & Observability
> **Goal:** Enterprise reliability, automated deployment pipelines, and zero-downtime scaling.

#### 7.1 Containerization & Local Development
- Multi-stage optimized `Dockerfile` for ASP.NET Core (.NET 10) and Angular (Nginx multi-stage build).
- Complete local `docker-compose.yml` environment:
  - ASP.NET Core API & Angular SPA (Nginx)
  - MS SQL Server 2022 / Azure SQL Edge
  - Redis Sentinel
  - EMQX MQTT Broker
  - RabbitMQ / Kafka
  - Prometheus, Grafana, Jaeger, Seq / Loki

#### 7.2 CI/CD Pipelines (GitHub Actions / GitLab CI)
- Automated Angular build & linting (`ng lint`, `ng test` with Vitest/Karma).
- Automated backend unit and integration test runs (.NET test with Testcontainers SQL Server).
- Container build and push to container registry (GHCR / ACR / ECR).
- Blue-Green / Canary zero-downtime deployments.

#### 7.3 Observability & Telemetry (OpenTelemetry)
- Standardize on **OpenTelemetry (OTel)** for distributed tracing, metrics, and logs.
- Export metrics to **Prometheus** and visualize with **Grafana** (API Latency p95/p99, SQL Query Duration, Ingestion Rate, Queue Depths, Active WebSocket Connections).
- Distributed tracing with **Jaeger** / **Tempo** to trace requests end-to-end: Angular $\rightarrow$ API Gateway $\rightarrow$ Service $\rightarrow$ SQL Server.
- High-performance structured logging with **Serilog** exported to **Seq** or **Grafana Loki**.

#### 7.4 Cloud Architecture & Auto-Scaling (Kubernetes / Azure / AWS)
- Deploy using **Kubernetes (K8s)** manifests or Helm charts.
- Configure Horizontal Pod Autoscaler (HPA) targeting CPU, memory, and queue lag (KEDA).
- High availability multi-zone SQL Server Always On Availability Groups with read-only replicas.

---

## 📊 Summary Comparison: POC vs. Scaled Enterprise Platform

| Dimension | Current POC | Scaled Enterprise Platform (Target) |
| :--- | :--- | :--- |
| **Architecture** | Monolith (MVC + ADO.NET) | Modular Clean Architecture / Event-Driven Microservices |
| **Frontend** | Razor Views + Bootstrap 5 + Vanilla JS | **Angular 19+ SPA** (Signals, RxJS, Material/Tailwind) + Mobile App |
| **Database** | Basic MS SQL Server (Raw ADO.NET) | **MS SQL Server / Azure SQL** (Columnstore Indexes, Table Partitioning, Temporal Tables) + Redis |
| **Max Concurrent Devices** | ~50–100 devices | 100,000+ devices |
| **Device Protocols** | HTTP REST Polling | MQTT 5.0, WebSockets, Matter, Zigbee Bridge |
| **Real-Time Latency** | Manual browser reload / polling | < 50ms push via SignalR / WebSockets to Angular |
| **Security & Auth** | None (Public endpoints) | OIDC/OAuth2, JWT, RBAC, SQL Row-Level Security, Rate Limiting |
| **Automation & Intelligence** | None (Manual toggling) | Event-Condition-Action Rule Engine, ML.NET Anomaly Detection |
| **Telemetry Ingestion** | Synchronous single-row writes | `SqlBulkCopy` / TVP Batch Ingestion via RabbitMQ |
| **Observability** | Console output | OpenTelemetry, Prometheus, Grafana, Jaeger, Serilog |
| **Deployment** | `dotnet run` (Local host) | Docker, Kubernetes (K8s), Helm, Automated GitHub Actions CI/CD |

---

## 🏁 Recommended Immediate Next Steps

To begin executing this scaling strategy immediately:
1. **Initiate Phase 1:** Refactor existing synchronous ADO.NET into non-blocking async Dapper / EF Core queries with cancellation tokens.
2. **Add Test Suite:** Set up an `NUnit` project with `Testcontainers MS SQL Server` for automated integration testing.
3. **Containerize:** Add a root `Dockerfile` and `docker-compose.yml` orchestrating SQL Server, Redis, and ASP.NET Core API.
4. **Bootstrap Angular App:** Initialize the decoupled **Angular 19** standalone project connected to the `/api/appliances` endpoints and SignalR hub.
