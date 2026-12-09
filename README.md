# 🍅 Tomato — Fullstack Food Delivery Platform

Nền tảng đặt đồ ăn trực tuyến đa nhà hàng, đa cổng (**Customer Portal**, **Admin Portal**, **Merchant Portal**) xây dựng theo kiến trúc **Clean Architecture** trên **.NET 10**, điều phối bằng **.NET Aspire**, lưu trữ với **PostgreSQL 16** + **Redis 7**, và giao diện **React 19 + Vite 7**.

---

## ✨ Tính năng chính

### 1. Customer Portal (`frontend/` — `:5173`)
- **Khám phá nhà hàng & Thực đơn thông minh**:
  - **Restaurant Collections**: Bộ sưu tập nhà hàng theo chủ đề (`Ăn sáng`, `Ăn đêm`, `Healthy`, `Đồ ăn nhanh`).
  - **Sticky Menu Category Navigation**: Thanh danh mục món ăn dính (sticky) tự động đồng bộ trạng thái active theo vùng cuộn (`IntersectionObserver`).
  - **Popular Dishes**: Xếp hạng món bán chạy, đánh giá cao và món nổi bật dựa trên dữ liệu đơn hàng và đánh giá thực tế.
- **Tìm kiếm & Lọc nâng cao**:
  - **Advanced Search**: Tự động gợi ý từ khóa theo tên món, nhà hàng và nguyên liệu (`/api/food/suggestions`).
  - **Search History**: Lưu lịch sử tìm kiếm, hỗ trợ tìm lại nhanh, xóa từng mục hoặc xóa toàn bộ.
  - **Smart Filters**: Lọc kết hợp theo điểm đánh giá, khoảng giá, thời gian giao dự kiến, chương trình ưu đãi và chế độ ăn.
- **Tùy chỉnh món ăn (Food Customization)**:
  - Chọn **Size (`S / M / L`)**, **Topping & Add-ons**, và **Preferences** (độ cay, lượng đường, đá, bỏ nguyên liệu không mong muốn).
  - Toàn bộ đơn giá cuối cùng được **Backend tính toán & xác thực độc lập** (không tin giá từ client) và lưu **snapshot tùy chọn + giá** vào từng `OrderItem` tại thời điểm đặt hàng.
- **Thanh toán, Khuyến mãi & Trải nghiệm người dùng**:
  - Hỗ trợ **3 phương thức thanh toán**: **Stripe Checkout**, **VNPay 2.1.0** (ký HMAC-SHA512 & xác thực callback `/api/order/vnpay_return`, `/api/order/vnpay_ipn`), và **Tiền mặt (COD)** kèm `IdempotencyKey` chống tạo trùng đơn.
  - **Flash Sale** thời gian thực, **săn mã giảm giá trên món cao cấp**, và **ưu đãi tự động theo số lượng** (`3+` phần `-5%`, `5+` phần `-10%`).
  - **Đánh giá kiểu sàn TMĐT** (điểm trung bình, thanh phân bố sao, lọc theo số sao), **Wishlist**, **Google OAuth 2.0**, theo dõi trạng thái đơn hàng (`/myorders`), và **Trợ lý AI Chatbot**.

### 2. Admin Portal (`admin/` — `:5174`) & Merchant Portal (`merchant/` — `:5175`)
- Quản trị thực đơn, tồn kho và cấu hình tùy chọn món ăn.
- Theo dõi & xử lý đơn hàng theo thời gian thực (hiển thị đầy đủ snapshot Size/Topping/Ghi chú món).
- Duyệt đăng ký đối tác nhà hàng, thống kê doanh thu & hoa hồng (`Chart.js`).
- Quản lý CMS (Banner, Chiến dịch, FAQ), Voucher, Flash Sale, Support Tickets và Media.

---

## 🏗️ Kiến trúc & Cấu trúc thư mục

```text
tomato-website/
├── backend-dotnet/
│   ├── Tomato.Domain/           # Entities, domain constants, business exceptions
│   ├── Tomato.Application/      # Services, DTOs, FluentValidation, repository & payment interfaces
│   ├── Tomato.Infrastructure/   # EF Core (Npgsql), Repositories, Stripe/VNPay/COD clients, Redis cache, SMTP
│   ├── Tomato.Api/              # REST Controllers, JWT/RBAC auth, CSRF middleware, Swagger, GlobalExceptionHandler
│   ├── Tomato.AppHost/          # .NET Aspire orchestrator (API + 3 Vite portals)
│   ├── Tomato.ServiceDefaults/  # OpenTelemetry, health checks, service discovery defaults
│   └── Tomato.Tests/            # xUnit unit & integration tests (46 tests)
├── frontend/                    # Customer Portal (React 19 + Vite 7 + Tailwind CSS + TanStack Query v5)
├── admin/                       # Admin Portal (React + Vite + Chart.js)
├── merchant/                    # Merchant Portal (React + Vite + Chart.js)
├── docker-compose.yml           # PostgreSQL 16, Redis 7, Backend & Frontend containers
└── .github/workflows/           # CI pipelines
```

---

## 🛠️ Tech Stack

| Thành phần | Công nghệ sử dụng |
| :--- | :--- |
| **Backend** | ASP.NET Core **.NET 10**, Clean Architecture, EF Core + Npgsql, FluentValidation, Serilog, Swashbuckle (Swagger) |
| **Orchestration** | **.NET Aspire** (`Tomato.AppHost`, `Tomato.ServiceDefaults`), Docker Compose |
| **Database & Cache** | PostgreSQL 16, Redis 7 |
| **Thanh toán & Auth** | Stripe Checkout & Webhook, VNPay 2.1.0 (HMAC-SHA512), JWT Bearer + RBAC, Google OAuth 2.0 |
| **Frontend** | React 19, Vite 7, Tailwind CSS 3, TanStack Query v5, Axios, React Router 7, Chart.js |
| **Testing** | xUnit, FluentAssertions, Moq, WebApplicationFactory, ESLint |

---

## 💻 Hướng dẫn cài đặt & Chạy Local

### Yêu cầu môi trường
- [.NET 10 SDK](https://dotnet.microsoft.com/download) & `aspire` CLI *(nếu chạy qua Aspire)*
- [Node.js](https://nodejs.org/) (v20+)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (để chạy PostgreSQL / Redis)

### 1. Cấu hình thanh toán (User Secrets cho `Tomato.Api`)
Để dùng **Stripe Checkout** và **VNPay Sandbox** ở local mà không lưu key nhạy cảm vào Git:

```powershell
# Stripe Test Secret Key (lấy tại Stripe Dashboard -> Developers -> API keys)
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project backend-dotnet/Tomato.Api

# VNPay Sandbox (đăng ký tại https://sandbox.vnpayment.vn/devreg/)
dotnet user-secrets set "VnPay:TmnCode" "MA_TMNCODE" --project backend-dotnet/Tomato.Api
dotnet user-secrets set "VnPay:HashSecret" "CHUOI_HASHSECRET" --project backend-dotnet/Tomato.Api
```

*(Nếu chưa cấu hình Stripe/VNPay key, bạn vẫn có thể đặt đơn bình thường bằng phương thức **Tiền mặt (COD)**).*

### 2. Chạy dự án

#### Cách 1: Chạy bằng .NET Aspire (Khuyên dùng)
1. Bật **Docker Desktop** và khởi động PostgreSQL container:
   ```powershell
   docker start tomato-postgres
   ```
2. Khởi chạy toàn bộ hệ thống (API + 3 Frontend Portals) từ thư mục gốc:
   ```powershell
   aspire run --apphost backend-dotnet/Tomato.AppHost
   ```
   *(Hoặc `dotnet run --project backend-dotnet/Tomato.AppHost`)*

#### Cách 2: Chạy thủ công từng terminal
```powershell
# 1. PostgreSQL
docker start tomato-postgres

# 2. Backend API (.NET 10)
dotnet run --project backend-dotnet/Tomato.Api --environment Development --urls http://localhost:4000

# 3. Customer Portal
cd frontend; npm install; npm run dev -- --port 5173

# 4. Admin Portal
cd admin; npm install; npm run dev -- --port 5174

# 5. Merchant Portal
cd merchant; npm install; npm run dev
```

#### Cách 3: Chạy bằng Docker Compose
```powershell
docker compose up -d
```

---

## 🌐 Đường dẫn truy cập

| Dịch vụ | URL Local |
| :--- | :--- |
| **Customer Portal** | http://localhost:5173 |
| **Admin Portal** | http://localhost:5174 |
| **Merchant Portal** | http://localhost:5175 |
| **Backend API** | http://localhost:4000 |
| **Swagger API Docs** | http://localhost:4000/api-docs |
| **Health Check** | http://localhost:4000/health |

---

## 🧪 Kiểm thử & Build

```powershell
# Chạy toàn bộ 46 unit & integration tests (.NET 10)
dotnet test backend-dotnet/Tomato.Tests/Tomato.Tests.csproj

# Kiểm tra lint & build cho 3 Frontend Portals
cd frontend; npm ci; npm run lint; npm run build
cd ../admin; npm ci; npm run lint; npm run build
cd ../merchant; npm ci; npm run lint; npm run build
```

---

**Tác giả:** Nguyễn Thế Nam · **GitHub:** https://github.com/nguyenthenam12a1ls-cell/tomato-website
