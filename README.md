<div align="center">

# Tomato — Multi-Vendor Food Delivery Platform

**Full-stack, multi-portal food delivery platform engineered with .NET 10 Clean Architecture, .NET Aspire, PostgreSQL 16, Redis 7, and React 19.**

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![.NET Aspire](https://img.shields.io/badge/.NET_Aspire-Orchestrated-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://learn.microsoft.com/dotnet/aspire/)
[![React 19](https://img.shields.io/badge/React-19-61DAFB?style=flat-square&logo=react&logoColor=black)](https://react.dev/)
[![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?style=flat-square&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Redis 7](https://img.shields.io/badge/Redis-7-DC382D?style=flat-square&logo=redis&logoColor=white)](https://redis.io/)
[![Tests](https://img.shields.io/badge/xUnit_Tests-46_Passing-2EA44F?style=flat-square&logo=xunit&logoColor=white)](#testing--verification)

[Architecture](#system-architecture) · [Engineering Highlights](#engineering-highlights) · [Core Capabilities](#core-capabilities) · [Tech Stack](#technology-stack) · [Getting Started](#getting-started) · [Testing](#testing--verification)

</div>

---

## Executive Summary

**Tomato** is a production-styled, multi-vendor food delivery system spanning three independent client applications (**Customer Portal**, **Admin Portal**, and **Merchant Portal**) unified by a **.NET 10** backend.

Rather than a basic CRUD storefront, the project focuses on **real-world e-commerce engineering challenges**: server-authoritative pricing, immutable order snapshots, idempotent payment orchestration across multiple gateways (Stripe & VNPay), atomic inventory reservation under concurrency, and Clean Architecture boundaries verified by automated unit and integration tests.

---

## System Architecture

```mermaid
flowchart LR
    subgraph Clients["Client Portals (React 19 + Vite 7)"]
        C["Customer Portal\n:5173"]
        A["Admin Portal\n:5174"]
        M["Merchant Portal\n:5175"]
    end

    subgraph Aspire[".NET Aspire AppHost (Tomato.AppHost)"]
        subgraph Backend["Tomato.Api (.NET 10) :4000"]
            API["REST Controllers · JWT/RBAC · CSRF · Rate Limiting"]
            APP["Tomato.Application\nUse Cases · DTOs · FluentValidation"]
            DOM["Tomato.Domain\nEntities · Business Exceptions · Constants"]
            INF["Tomato.Infrastructure\nEF Core · Repositories · Payment & Cache Clients"]
            API --> APP --> DOM
            API --> INF --> APP
        end
        SD["Tomato.ServiceDefaults\nOpenTelemetry · Health Checks"]
        API -.-> SD
    end

    subgraph Storage["Persistence & Caching"]
        PG[("PostgreSQL 16")]
        RD[("Redis 7")]
    end

    subgraph External["External Integrations"]
        ST["Stripe Checkout & Webhooks"]
        VN["VNPay 2.1.0 Gateway"]
        GG["Google OAuth 2.0 & Gemini AI"]
        SM["SMTP Mailer"]
    end

    C & A & M -->|HTTPS / REST + JWT| API
    INF --> PG & RD
    INF --> ST & VN & GG & SM
```

---

## Engineering Highlights

Key architectural decisions implemented in the codebase:

| Area | Implementation & Engineering Rationale |
| :--- | :--- |
| **Server-Authoritative Pricing & Snapshots** | Client-submitted item prices are ignored during cart/order creation. `FoodCustomizationCalculator` recomputes final unit prices from database base prices, active Flash Sales, selected **Size (`S`/`M`/`L`)**, **Toppings**, and **Preferences**, then persists an immutable snapshot (`BasePrice`, `FoodPrice`, `OptionsSummary`, `OptionsJson`) on `OrderItem` so historical receipts never drift if menu prices change. |
| **Idempotent & Lock-Safe Checkout** | Checkout accepts a client-generated `IdempotencyKey` enforced by a PostgreSQL unique constraint (`23505` conflict recovery) to prevent duplicate orders on retries. Inventory (`StockQuantity`) is decremented atomically inside a DB transaction (`ExecuteUpdateAsync` with `StockQuantity >= qty`), while external HTTP calls to Stripe/VNPay execute **outside** the transaction—with automatic compensating stock/order rollback (`DeleteUnpaidAndRestoreStockAsync`) if payment initiation fails. |
| **Multi-Gateway Payment Strategy** | Abstracted behind `IPaymentClient` & `IPaymentClientFactory`: supports **Stripe Checkout** (with session verification and HMAC-SHA256 webhook signature validation), **VNPay 2.1.0** (canonical sorted query string with `WebUtility.UrlEncode`, HMAC-SHA512 signing, and constant-time `CryptographicOperations.FixedTimeEquals` callback/IPN verification), and **COD**. |
| **Security & API Hardening** | JWT Bearer authentication with policy-based RBAC (`AdminOnly`, `AuthenticatedUser`), custom `CsrfOriginCheckMiddleware`, fixed-window rate limiting, FluentValidation request pipelines, and centralized `GlobalExceptionHandler` translating domain exceptions (`BusinessRuleException`, `ConflictException`, `ForbiddenAccessException`) into consistent JSON error contracts. |
| **Observability & Background Workers** | Orchestrated via `.NET Aspire` with `Tomato.ServiceDefaults` (OpenTelemetry tracing/metrics and `/health` probes), Serilog structured logging, Swagger/OpenAPI (`/api-docs`), and hosted background workers for Flash Sale expiration and unpaid order cleanup. |

---

## Core Capabilities

### Customer Portal (`frontend/` — `:5173`)
- **Discovery & Restaurant Experience**: Curated **Restaurant Collections** (*Breakfast*, *Late Night*, *Healthy*, *Fast Food*), **Popular Dishes** ranked by order/review aggregates, and **Sticky Menu Category Navigation** synchronized via `IntersectionObserver`.
- **Advanced Search & Smart Filtering**: Real-time autocomplete suggestions across dish names, restaurants, and ingredients (`/api/food/suggestions`), persistent **Search History** (re-search, delete item, clear all), and **Smart Filters** (rating, price range, estimated delivery time, promotions, dietary mode).
- **Food Customization**: Interactive `FoodCustomizer` supporting Size (`S`/`M`/`L`), multi-select Toppings & Add-ons, and Preferences (spice/sugar/ice levels, excluded ingredients) with live price preview and backend verification.
- **Promotions, Checkout & Account**: Real-time Flash Sales, voucher hunting on premium items, automatic tiered bulk discounts (`3+` items `-5%`, `5+` items `-10%`), e-commerce-style product reviews (rating summary, star distribution, filtering), Wishlist, Google OAuth 2.0, order tracking (`/myorders`), and Gemini AI assistant.

### Admin (`admin/` — `:5174`) & Merchant (`merchant/` — `:5175`) Portals
- **Operations & Fulfillment**: End-to-end order lifecycle management displaying full item customization snapshots (`OptionsSummary`), payment status, and cancellation tracking.
- **Catalog, CMS & Analytics**: Menu & inventory management, merchant onboarding approval, revenue & commission analytics (`Chart.js`), Banner/Campaign CMS, FAQs, Vouchers, Flash Sales, Support Tickets, and Media storage.

---

## Technology Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend** | ASP.NET Core **.NET 10**, Clean Architecture, Entity Framework Core, Npgsql, FluentValidation, Serilog, Swashbuckle |
| **Orchestration & Infra** | **.NET Aspire** (`Tomato.AppHost`, `Tomato.ServiceDefaults`), Docker, Docker Compose, GitHub Actions |
| **Data & Caching** | PostgreSQL 16, Redis 7 |
| **Frontend** | React 19, Vite 7, Tailwind CSS 3, TanStack Query v5, React Router 7, Axios, Chart.js |
| **Testing & Quality** | xUnit, FluentAssertions, Moq, `WebApplicationFactory`, ESLint |

---

## Repository Structure

```text
tomato-website/
├── backend-dotnet/
│   ├── Tomato.Domain/              # Enterprise entities, domain constants, custom exceptions
│   ├── Tomato.Application/         # Business services, DTOs, Auto-mappings, FluentValidation, interfaces
│   ├── Tomato.Infrastructure/      # EF Core DbContext, repositories, Stripe/VNPay/SMTP/Redis clients
│   ├── Tomato.Api/                 # Controllers, JWT/RBAC policies, CSRF middleware, Swagger, DI setup
│   ├── Tomato.AppHost/             # .NET Aspire distributed application host
│   ├── Tomato.ServiceDefaults/     # OpenTelemetry, health checks, service discovery defaults
│   ├── Tomato.Tests/               # Unit & integration test suite (46 passing tests)
│   └── Dockerfile                  # Multi-stage container build for Tomato.Api
├── frontend/                       # Customer Portal (React 19 + Vite 7)
├── admin/                          # Admin Portal (React + Vite + Chart.js)
├── merchant/                       # Merchant Portal (React + Vite + Chart.js)
├── docker-compose.yml              # Containerized PostgreSQL 16, Redis 7, API, and portals
└── .github/workflows/              # Automated CI build and test pipelines
```

---

## Configuration

Secrets are isolated from source control via **.NET User Secrets** (`Tomato.Api`) or environment variables:

| Setting (`appsettings` / User Secrets) | Environment Fallback | Description |
| :--- | :--- | :--- |
| `ConnectionStrings:DefaultConnection` | `DATABASE_URL` | PostgreSQL 16 connection string |
| `Jwt:Secret` | `JWT_SECRET` | JWT signing key (minimum 32 characters) |
| `Stripe:SecretKey` | `STRIPE_SECRET_KEY` | Stripe Checkout & Refund secret key |
| `Stripe:WebhookSecret` | `STRIPE_WEBHOOK_SECRET` | Stripe webhook signing secret *(optional for local dev)* |
| `VnPay:TmnCode` | `VNP_TMNCODE` | VNPay Merchant Terminal ID |
| `VnPay:HashSecret` | `VNP_HASHSECRET` | VNPay HMAC-SHA512 secret key |
| `Google:ClientId` / `Google:ClientSecret` | `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET` | Google OAuth 2.0 credentials |
| `Gemini:ApiKey` | `GEMINI_API_KEY` | Google Gemini API key for AI assistant |
| `Redis:Url` | `REDIS_URL` | Redis connection string *(optional)* |

```powershell
# Configure Stripe & VNPay Sandbox locally via .NET User Secrets
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project backend-dotnet/Tomato.Api
dotnet user-secrets set "VnPay:TmnCode" "YOUR_TMN_CODE" --project backend-dotnet/Tomato.Api
dotnet user-secrets set "VnPay:HashSecret" "YOUR_HASH_SECRET" --project backend-dotnet/Tomato.Api
```

> **Note:** Cash on Delivery (`COD`) works out of the box without external payment gateway credentials.

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download) & `aspire` CLI *(optional, for Aspire orchestration)*
- [Node.js](https://nodejs.org/) (v20+)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### Option 1: .NET Aspire (Recommended)
```powershell
# 1. Start PostgreSQL container
docker start tomato-postgres

# 2. Launch API + Customer, Admin, and Merchant portals together
aspire run --apphost backend-dotnet/Tomato.AppHost
```
*(Alternative without `aspire` CLI: `dotnet run --project backend-dotnet/Tomato.AppHost`)*

### Option 2: Manual Development
```powershell
docker start tomato-postgres
dotnet run --project backend-dotnet/Tomato.Api --environment Development --urls http://localhost:4000

# In separate terminals:
cd frontend; npm install; npm run dev -- --port 5173
cd admin;    npm install; npm run dev -- --port 5174
cd merchant; npm install; npm run dev
```

### Option 3: Docker Compose
```powershell
docker compose up -d
```

### Local Service Endpoints

| Service | URL |
| :--- | :--- |
| **Customer Portal** | http://localhost:5173 |
| **Admin Portal** | http://localhost:5174 |
| **Merchant Portal** | http://localhost:5175 |
| **Backend API** | http://localhost:4000 |
| **Swagger / OpenAPI** | http://localhost:4000/api-docs |
| **Health Check** | http://localhost:4000/health |

---

## Testing & Verification

```powershell
# Run full backend unit & integration test suite (46 tests)
dotnet test backend-dotnet/Tomato.Tests/Tomato.Tests.csproj

# Lint and build all three React portals
cd frontend; npm ci; npm run lint; npm run build
cd ../admin; npm ci; npm run lint; npm run build
cd ../merchant; npm ci; npm run lint; npm run build
```

---

<div align="center">
  Designed & Engineered by <strong>Nguyễn Thế Nam</strong> · <a href="https://github.com/nguyenthenam12a1ls-cell/tomato-website">GitHub Repository</a>
</div>
