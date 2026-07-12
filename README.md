# 🍅 Tomato - Fullstack Food Delivery Web Application

<div align="center">
  <!-- Thêm link video demo hoặc ảnh chụp màn hình chính vào đây -->
  <img src="./frontend/public/placeholder.jpg" alt="Tomato Homepage" width="800"/>
  
  <p><strong>Nền tảng đặt đồ ăn trực tuyến hiện đại, nhanh chóng và cá nhân hóa.</strong></p>
</div>

## 🌟 Giới thiệu
Tomato là một ứng dụng Fullstack Food Delivery hoàn chỉnh được xây dựng từ con số 0. Dự án cung cấp trải nghiệm mua sắm mượt mà cho người dùng cuối (User) và một hệ thống quản trị mạnh mẽ dành cho cửa hàng (Admin), tập trung vào hiệu năng, bảo mật và trải nghiệm người dùng (UX/UI).

## 🚀 Tính năng nổi bật

### Dành cho Khách hàng (End-User)
- **Auth & Bảo mật:** Xác thực JWT, đăng nhập bằng Google OAuth 2.0. Đổi/Quên mật khẩu an toàn.
- **Mua sắm thông minh:** 
  - Giao diện giỏ hàng mượt mà.
  - Tích hợp tính năng **Flash Sale** (đếm ngược thời gian thực, tự động tính giá sale).
  - Tích hợp Voucher/Promo code giảm giá (theo % hoặc số tiền cố định, điều kiện đơn tối thiểu).
- **Gợi ý Cá nhân hóa (AI Recommendation):** Gợi ý món ăn dựa trên lịch sử mua hàng của người dùng (Category tracking).
- **Thanh toán Đa kênh:** 
  - Thanh toán khi nhận hàng (COD).
  - Thanh toán thẻ quốc tế qua **Stripe**.
  - Thanh toán nội địa qua **VNPay**.
- **Quản lý Cá nhân:**
  - Theo dõi lịch sử đơn hàng và trạng thái trực tiếp.
  - Hủy đơn hàng (khi đang xử lý).
  - Quản lý danh sách Yêu thích (Wishlist).
  - Đánh giá và bình luận món ăn (Reviews).
- **Tương tác:** Trợ lý ảo Chatbot (FAQ) tự động giải đáp thắc mắc.

### Dành cho Quản trị viên (Admin Panel)
- **Quản lý Thực đơn & Nhà hàng:** Thêm, sửa, xóa món ăn, upload ảnh qua Multer.
- **Quản lý Đơn hàng:** Xem danh sách, cập nhật trạng thái đơn (Processing, Out for delivery, Delivered).
- **Hệ thống Marketing:** Tạo Flash Sale, phát hành Voucher với giới hạn số lần dùng và ngày hết hạn.

## 🛠️ Công nghệ sử dụng (Tech Stack)

### Frontend
- **React.js 18** (Vite)
- **Tailwind CSS** (Styling & Responsive Design)
- **React Router DOM** (Routing)
- **React Query (TanStack Query)** (Data Fetching & Caching)
- **Zustand / Context API** (State Management)

### Backend
- **Node.js & Express.js**
- **Prisma ORM** (Database Management)
- **PostgreSQL** (Database)
- **JWT & Passport.js** (Authentication & OAuth)
- **Multer** (Image Upload)
- **Stripe & VNPay SDK** (Payment Gateway)
- **Swagger** (API Documentation)

### Architecture & Security
- Rate Limiting (express-rate-limit)
- Security Headers (Helmet)
- Error Boundary & Global Error Handling (asyncHandler)
- Lazy Loading & Image Optimization

## 💻 Hướng dẫn Cài đặt & Chạy Local

### Yêu cầu hệ thống
- Node.js (v18 trở lên)
- PostgreSQL (Cài đặt local hoặc dùng DBaaS như Supabase/Neon)

### 1. Clone dự án
```bash
git clone https://github.com/yourusername/tomato-website.git
cd tomato-website
```

### 2. Cài đặt Backend
```bash
cd backend
npm install
```
- Tạo file `.env` trong thư mục `backend` và điền các biến môi trường (xem file `.env.example`).
- Chạy Prisma Migration để tạo bảng trong Database:
```bash
npx prisma migrate dev --name init
npx prisma generate
```
- Khởi động server Backend:
```bash
npm run dev
```
*(Backend sẽ chạy ở `http://localhost:4000`, tài liệu API Swagger tại `http://localhost:4000/api-docs`)*

### 3. Cài đặt Frontend
```bash
cd ../frontend
npm install
```
- Tạo file `.env` trong thư mục `frontend`:
```env
VITE_API_URL=http://localhost:4000
```
- Khởi động Frontend:
```bash
npm run dev
```
*(Frontend sẽ chạy ở `http://localhost:5174` hoặc port tương tự do Vite cấp)*

### 4. Cài đặt Admin Panel
```bash
cd ../admin
npm install
```
- Khởi động Admin Panel:
```bash
npm run dev
```

## 📸 Ảnh chụp màn hình (Screenshots)
*(Chèn ảnh chụp màn hình các trang chính: Homepage, Cart, Profile, Admin Dashboard vào đây để làm nổi bật README)*

---
**Tác giả:** Nguyễn Thế Nam  
**Email:**   
**Link Github:** https://github.com/Kiritox1103
