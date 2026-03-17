# .NET Starter Template – API Monetization Gateway

A comprehensive .NET 8 Web API starter template extended with an API monetization gateway: dynamic tiers, rate limiting, monthly quotas, usage tracking, and pricing summaries. It also retains the original authentication, authorization, logging, and CRUD operations for users, roles, and permissions.

## 🚀 Features

### Core Features
- **.NET 8** Web API
- **Entity Framework Core** with SQL Server
- **ASP.NET Core Identity** for authentication
- **JWT Bearer Authentication**
- **Serilog** structured logging
- **Swagger/OpenAPI** documentation
- **Repository Pattern** implementation
- **Service Layer** architecture
- **AutoMapper** for object mapping
- **Health Checks** for monitoring

### Logging & Monitoring
- Structured logging with Serilog
- Error handling middleware
- Health check endpoints

## 📁 Project Structure

```
DotNet Starter Template/
├── Controllers/           # API Controllers
│   ├── AuthController.cs
│   ├── UsersController.cs
│   ├── RolesController.cs
│   └── PermissionsController.cs
├── Models/
│   ├── Entities/          # Database entities
│   ├── DTOs/              # Data Transfer Objects
│   ├── ViewModels/        # API response models
│   └── Common/            # Shared models
├── Services/
│   ├── Interfaces/        # Service contracts
│   └── Implementations/   # Service implementations
├── Repositories/
│   ├── Interfaces/        # Repository contracts
│   └── Implementations/   # Repository implementations
├── Data/
│   └── ApplicationDbContext.cs
├── Middleware/
│   ├── ErrorHandlingMiddleware.cs
│   └── RequestLoggingMiddleware.cs
└── Program.cs
```

## 🛠️ Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server (LocalDB or full instance)
- Visual Studio 2022 or VS Code

### Installation

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd "DotNet Starter Template"
   ```

2. **Update connection string**
   Edit `appsettings.json` and update the connection string:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=LAPTOP-89AQ3V82\\SQLEXPRESS01;Database=apiMonetize;User Id=sa;Password=abdu@1234;TrustServerCertificate=true;MultipleActiveResultSets=true"
     }
   }
   ```

3. **Run the application**
   ```bash
   dotnet run
   ```

4. **Access the API**
   - API: `http://localhost:5000`
   - Swagger UI: `http://localhost:5000/swagger`
   - Health Check: `http://localhost:5000/health`

##  Key Monetized API Endpoint

- `GET /api/monetized/data` – Example endpoint protected by the monetization gateway (API key + rate limiting + quota).

## 🔧 Configuration

JWT authentication and Serilog logging are configured via `appsettings.json`. For this challenge, the focus is on the monetization gateway behaviour rather than the full auth/RBAC feature set.

## 🗄️ Database Schema (Including Monetization)

### Core Identity & RBAC Tables
- **AspNetUsers** - User accounts (extended with custom fields)
- **AspNetRoles** - User roles (extended with custom fields)
- **AspNetUserRoles** - User-role assignments
- **Permissions** - System permissions
- **RolePermissions** - Role-permission assignments
- **Logs** - Application logs (Serilog)

### Monetization Tables
- **Tiers**
  - `Id`, `Name`, `MonthlyQuota`, `RateLimitPerSecond`, `MonthlyPrice`, `IsActive`
  - Seeded with:
    - **Free**: 100 requests/month, 2 req/sec, $0
    - **Pro**: 100,000 requests/month, 10 req/sec, $50
- **Customers**
  - `Id`, `Name`, `ApiKey`, `Email`, `TierId`, `IsActive`
  - Links an external customer to a monetization tier via an API key.
- **ApiUsageLogs**
  - `Id`, `CustomerId`, `UserId`, `Endpoint`, `TimestampUtc`
  - Stores one row per successful API call for auditing and aggregation.
- **MonthlyUsageSummaries**
  - `Id`, `CustomerId`, `MonthUtc`, `Endpoint`, `TotalRequests`, `TierName`, `MonthlyPrice`, `CalculatedCost`
  - Aggregated monthly usage per customer and endpoint plus pricing snapshot.

### ERD Overview (Textual)

- `Customer (TierId) -> Tier (Id)` : many customers per tier.
- `ApiUsageLog (CustomerId) -> Customer (Id)` : many logs per customer.
- `MonthlyUsageSummary (CustomerId) -> Customer (Id)` : many summaries per customer.

This structure keeps **tier configuration dynamic** (stored in `Tiers`) and enables efficient querying of raw and aggregated usage.

### ERD Diagram (Mermaid)

```mermaid
erDiagram
    Tier ||--o{ Customer : "has"
    Customer ||--o{ ApiUsageLog : "generates"
    Customer ||--o{ MonthlyUsageSummary : "summarized into"

    Tier {
        int Id
        string Name
        int MonthlyQuota
        int RateLimitPerSecond
        decimal MonthlyPrice
    }

    Customer {
        guid Id
        string Name
        string ApiKey
        string Email
        int TierId
        bool IsActive
    }

    ApiUsageLog {
        long Id
        guid CustomerId
        string UserId
        string Endpoint
        datetime TimestampUtc
    }

    MonthlyUsageSummary {
        long Id
        guid CustomerId
        datetime MonthUtc
        string Endpoint
        int TotalRequests
        string TierName
        decimal MonthlyPrice
        decimal CalculatedCost
    }
```

## 🧱 Architecture Overview

At a high level:

- **External Client / Angular App**
  - Sends requests to the gateway with headers:
    - `X-Api-Key`: customer API key (required for monetized endpoints).
    - `X-User-Id`: optional logical user identifier for tracking.
- **Monetization Gateway (this API)**
  - **MonetizationGatewayMiddleware**
    - Validates `X-Api-Key` via `IMonetizationCustomerResolver`.
    - Applies per-second and monthly quota checks via `IRateLimitService`.
    - Logs successful calls via `IApiUsageLogger`.
  - **MonetizedDemoController**
    - Example protected API: `GET /api/monetized/data`.
  - **BackgroundService – MonthlyUsageAggregator**
    - Periodically aggregates `ApiUsageLogs` into `MonthlyUsageSummaries`.
- **SQL Server (SSMS)**
  - Stores identity data, permissions, monetization entities, logs, and summaries.

### System Architecture Diagram (Mermaid)

```mermaid
flowchart LR
    subgraph Client
        A[External Client / Angular App]
    end

    subgraph Gateway[API Monetization Gateway (.NET 8)]
        MMW[MonetizationGatewayMiddleware]
        CTRL[MonetizedDemoController]
        BKG[MonthlyUsageAggregator (BackgroundService)]
    end

    subgraph DB[(SQL Server - apiMonetize)]
        TBL1[Tiers]
        TBL2[Customers]
        TBL3[ApiUsageLogs]
        TBL4[MonthlyUsageSummaries]
    end

    A -->|HTTP + X-Api-Key, X-User-Id| MMW
    MMW -->|Authorized & within limits| CTRL
    MMW -->|Log success| TBL3

    BKG -->|Read aggregated usage| TBL3
    BKG -->|Write monthly summaries| TBL4

    MMW -->|Read tier + customer| TBL1
    MMW -->|Read customer by ApiKey| TBL2
```

## 🧪 Testing the API & Monetization Gateway

### Using Swagger UI
1. Navigate to `http://localhost:5000/swagger`
2. Call the `GET /api/monetized/data` endpoint
3. Add header `X-Api-Key: <your-api-key>` (and optional `X-User-Id`)

### Using PowerShell (Monetized Endpoint)

Assuming you have a `Customer` row with an API key (e.g. `my-free-api-key`):

```powershell
Invoke-RestMethod -Uri "http://localhost:5000/api/monetized/data" -Method Get -Headers @{ "X-Api-Key" = "my-free-api-key"; "X-User-Id" = "user-123" }
```

If you exceed the per-second or monthly limits for that key, the gateway will respond with `HTTP 429` and a JSON body describing the violation.

## 🧪 Automated Tests

Automated tests live in the `DotNet Starter Template.Tests` project:

- **Unit tests**
  - `RateLimitServiceTests` verify:
    - Requests under per-second limit are allowed.
    - Exceeding per-second limit returns `PerSecondLimitExceeded`.
    - Exceeding monthly quota returns `MonthlyQuotaExceeded`.
- **Integration tests**
  - `MonetizationGatewayIntegrationTests` spin up the full API in memory and:
    - Validate that a valid `X-Api-Key` can access `/api/monetized/data` and logs usage.
    - Validate that exceeding a small seeded monthly quota returns `HTTP 429`.

Run all tests:

```bash
dotnet test
```

## 🧑‍💻 Angular Integration Example

From an Angular service using `HttpClient`:

```ts
// monetization.service.ts
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class MonetizationService {
  private readonly baseUrl = 'http://localhost:5000';
  private readonly apiKey = 'my-free-api-key';

  constructor(private http: HttpClient) {}

  getMonetizedData(userId: string): Observable<any> {
    const headers = new HttpHeaders({
      'X-Api-Key': this.apiKey,
      'X-User-Id': userId
    });

    return this.http.get(`${this.baseUrl}/api/monetized/data`, { headers });
  }
}
```

This demonstrates how an Angular SPA or other frontend can consume monetized APIs with tier-based enforcement.

## 🐳 Docker

### Build Image

```bash
docker build -t monetization-gateway .
```

### Run Container

```bash
docker run -p 8080:8080 -e "ConnectionStrings__DefaultConnection=Server=LAPTOP-89AQ3V82\\SQLEXPRESS01;Database=apiMonetize;User Id=sa;Password=abdu@1234;TrustServerCertificate=true;MultipleActiveResultSets=true" monetization-gateway
```

The API will be available at `http://localhost:8080`, with Swagger at `http://localhost:8080/swagger`.

> Note: In a real deployment you would typically use `docker-compose` or Kubernetes to run SQL Server alongside this gateway container.

## ✅ Challenge Tasks and Where They Are Implemented

### 1. Solution Design (Architecture + ERD)

- **What was required**: Draw system architecture and ERD diagrams of the proposed solution.
- **Where it is implemented**:
  - **ERD (data model) description**: Monetization tables and relationships are documented in  
    `Database Schema (Including Monetization)` section.
  - **ERD diagram**:  
    `README.md` → `### ERD Diagram (Mermaid)` (Tier, Customer, ApiUsageLog, MonthlyUsageSummary).
  - **System architecture description**:  
    `README.md` → `## 🧱 Architecture Overview` (client → gateway → DB + background service).
  - **System architecture diagram**:  
    `README.md` → `### System Architecture Diagram (Mermaid)`.

### 2. Rate Limiting and Tier Enforcement

- **What was required**:
  - Enforce per-second rate limit and monthly quota.
  - Return HTTP 429 for violations.
  - Keep tier configuration dynamic and configurable.
- **Where it is implemented**:
  - **Tier configuration (dynamic)**:
    - `Models/Entities/Tier.cs` – `MonthlyQuota`, `RateLimitPerSecond`, `MonthlyPrice`, `IsActive`.
    - Seeded tiers (Free, Pro) in `Data/ApplicationDbContext.cs` → `SeedData`.
  - **Customer → Tier mapping**:
    - `Models/Entities/Customer.cs` – `TierId`, navigation to `Tier`, `ApiKey`.
    - `IMonetizationCustomerResolver` / `MonetizationCustomerResolver` resolve `X-Api-Key` to `Customer` + `Tier`.
  - **Rate limiting + monthly quota logic**:
    - `IRateLimitService` / `RateLimitService` – uses `ApiUsageLogs` to enforce:
      - Per-second limit based on current UTC second.
      - Monthly quota based on current month.
  - **HTTP 429 handling and enforcement**:
    - `MonetizationGatewayMiddleware` – calls `IRateLimitService` and returns `429` with a structured JSON body when:
      - Per-second limit exceeded (`"Per-second rate limit exceeded for your tier."`).
      - Monthly quota exceeded (`"Monthly quota exceeded for your tier."`).

### 3. API Usage Tracking and Monthly Pricing Job

- **What was required**:
  - Log every successful API call with: customer ID, user ID, endpoint, timestamp.
  - A backend job that summarizes monthly endpoint usage and pricing per customer and stores it in the database.
- **Where it is implemented**:
  - **Usage logging**:
    - `Models/Entities/ApiUsageLog.cs` – fields: `CustomerId`, `UserId`, `Endpoint`, `TimestampUtc`.
    - `IApiUsageLogger` / `ApiUsageLogger` – writes one row per successful (2xx) call.
    - `MonetizationGatewayMiddleware` – after the downstream pipeline returns 2xx, calls `IApiUsageLogger.LogSuccessAsync(...)`.
  - **Monthly summary + pricing**:
    - `Models/Entities/MonthlyUsageSummary.cs` – total requests, tier name, monthly price, calculated cost per customer/endpoint/month.
    - `MonthlyUsageAggregator` (`Services/Implementations/MonthlyUsageAggregator.cs`) – a `BackgroundService` that:
      - Aggregates `ApiUsageLogs` by customer, endpoint, month.
      - Upserts rows in `MonthlyUsageSummaries` and copies `TierName`, `MonthlyPrice`, `CalculatedCost`.
    - Registered in DI as a hosted service in `Program.cs`.

### 4. Testing

- **What was required**:
  - Unit tests for rate limit logic.
  - Integration tests covering end-to-end Monetization API gateway behaviour.
- **Where it is implemented**:
  - **Unit tests (rate limiting)**:
    - Project: `DotNet Starter Template.Tests`.
    - File: `RateLimitServiceTests.cs` – verifies:
      - Requests below per-second limit are allowed.
      - Per-second limit exceeded returns `PerSecondLimitExceeded`.
      - Monthly quota exceeded returns `MonthlyQuotaExceeded`.
  - **Integration tests (gateway behaviour)**:
    - File: `MonetizationGatewayIntegrationTests.cs` – uses `WebApplicationFactory<Program>` and in-memory EF:
      - Seeds tiers and a test customer.
      - Verifies a valid `X-Api-Key` can call `/api/monetized/data` and that `ApiUsageLogs` is written.
      - Verifies exceeding a seeded monthly quota returns HTTP 429.
  - **How to run tests**:
    - `README.md` → `## 🧪 Automated Tests` – `dotnet test`.

### 5. Docker Image and README Instructions

- **What was required**:
  - Provide a Docker image for the coding challenge with instructions on how to run it.
- **Where it is implemented**:
  - **Dockerfile**:
    - Root `Dockerfile` – multi-stage build (SDK → publish → ASP.NET runtime) exposing port 8080.
  - **Build & run instructions**:
    - `README.md` → `## 🐳 Docker` – shows:
      - `docker build -t monetization-gateway .`
      - `docker run -p 8080:8080 -e "ConnectionStrings__DefaultConnection=..." monetization-gateway`
  - This image runs the monetization gateway with the same behaviour as the local `dotnet run` setup.



