# 🏠 Smart Home Appliance Dashboard

A full-stack ASP.NET Core MVC web application with REST Web API, ADO.NET MS SQL integration, and a responsive HTML5/CSS3/JavaScript UI featuring real-time power monitoring, CRUD operations, and live search across home appliances.

## Tech Stack

- **Backend:** ASP.NET Core MVC (.NET 10), C#, Web API, ADO.NET
- **Database:** MS SQL Server
- **Frontend:** HTML5, CSS3, JavaScript, Bootstrap 5, Chart.js
- **API Docs:** Swagger / OpenAPI

## Features

- Dashboard with live stats (active appliances, total power usage)
- Power usage bar chart by room (Chart.js)
- Live search filter (JavaScript)
- Full CRUD — Add, Edit, Delete appliances
- Toggle ON/OFF per appliance
- REST API at `/api/appliances` with Swagger UI at `/swagger`
- Repository pattern with ADO.NET (swappable to in-memory for dev)

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- MS SQL Server (optional — falls back to in-memory if not configured)

### Run locally

```bash
git clone https://github.com/<your-username>/SmartHomeApplianceDashboard.git
cd SmartHomeApplianceDashboard/ApplianceDashboard
dotnet run
```

### Connect to SQL Server (optional)

1. Run `Database/schema.sql` against your SQL Server instance
2. Set the connection string in `appsettings.json`:

```json
"ConnectionStrings": {
  "ApplianceDb": "Server=localhost;Database=ApplianceDashboard;Trusted_Connection=True;"
}
```

## Project Structure

```
ApplianceDashboard/
├── Controllers/        # MVC + Web API controllers
├── Models/             # Appliance entity
├── Services/           # Business logic layer
├── Repositories/       # IApplianceRepository, ADO.NET + In-Memory implementations
├── Views/              # Razor views (HTML5 + Bootstrap)
├── wwwroot/            # CSS, JS static assets
└── Database/           # SQL schema & seed script
```

## API Endpoints

| Method | Route | Description |
|--------|-------|-------------|
| GET | `/api/appliances` | Get all appliances |
| GET | `/api/appliances/{id}` | Get by ID |
| GET | `/api/appliances/stats` | Dashboard stats |
| POST | `/api/appliances` | Create appliance |
| PUT | `/api/appliances/{id}` | Update appliance |
| DELETE | `/api/appliances/{id}` | Delete appliance |
| PATCH | `/api/appliances/{id}/toggle` | Toggle ON/OFF |
