# LVCloneExam (ASP.NET Core MVC + Identity + EF Core SQLite)

Project mô phỏng website thương mại điện tử theo layout trang chủ Louis Vuitton (theo ảnh bạn gửi), dùng để nộp bài thi cuối kỳ.

## Công nghệ
- ASP.NET Core MVC (.NET 8)
- Identity (Đăng nhập/Đăng ký, phân quyền Admin)
- EF Core + SQLite
- Session (Giỏ hàng, Yêu thích)

## Tài khoản demo
- **Admin**
  - Email: `admin@demo.com`
  - Password: `Admin@123`

> Khi chạy lần đầu, hệ thống tự tạo DB + seed dữ liệu (admin, danh mục, sản phẩm).

## Chạy trên Visual Studio Community 2022
1. Giải nén zip.
2. Mở file `LVCloneExam.sln`
3. Visual Studio sẽ restore NuGet packages (cần internet).
4. Run (F5).

### Lưu ý
- DB SQLite sẽ tạo file `lvcloneexam.db` (cùng thư mục chạy).
- Ảnh sản phẩm/danh mục nằm trong: `wwwroot/assets/lv` (được copy từ file zip bạn cung cấp).
- App đã cấu hình MIME type cho `.avif` và `.webp`.

## Tính năng
### Người dùng
- Trang chủ giống layout mẫu (hero + block danh mục + section sản phẩm + banner)
- Xem danh mục: `/category/{slug}`
- Xem chi tiết sản phẩm: `/product/{slug}`
- Giỏ hàng (Session): thêm/xóa/cập nhật số lượng
- Yêu thích (Session): toggle like
- Checkout: tạo đơn hàng + giao dịch thanh toán **mô phỏng**

### Admin
- URL: `/Admin`
- Quản lý danh mục (CRUD/ẩn)
- Quản lý sản phẩm (CRUD/ẩn)
- Quản lý đơn hàng (xem chi tiết, cập nhật trạng thái)
- Danh sách giao dịch thanh toán (mô phỏng)

## Gợi ý kiểm thử nhanh
1. Vào trang chủ → Thêm vài sản phẩm vào giỏ
2. Vào giỏ → Tiến hành thanh toán → Chọn MoMo/VNPay → Đặt hàng
3. Đăng nhập admin → `/Admin/Orders` xem đơn mới + cập nhật trạng thái

---

*Project dùng cho mục đích học tập/thi cuối kỳ.*
