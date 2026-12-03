
# ĐẶC TẢ YÊU CẦU PHẦN MỀM
## Dự án: Hệ thống đấu giá trực tuyến

## 1. Giới thiệu

### 1.1. Mục đích
Xây dựng hệ thống đấu giá trực tuyến cho phép nhiều
người dùng theo dõi và tham gia trả giá trong cùng
một phiên đấu giá.

### 1.2. Phạm vi
Hệ thống hỗ trợ tạo phiên đấu giá, gửi mức giá,
kiểm tra giá, cập nhật dữ liệu realtime, lưu lịch sử
và xác định người chiến thắng.

### 1.3. Đối tượng sử dụng
- Khách truy cập.
- Người dùng đã đăng nhập.
- Quản trị viên.
- Hệ thống xử lý tự động.

## 2. Yêu cầu chức năng

| Mã | Chức năng | Mô tả |
|---|---|---|
| FR-01 | Đăng nhập | Xác thực tài khoản người dùng |
| FR-02 | Tạo phiên | Tạo phiên đấu giá mới |
| FR-03 | Danh sách phiên | Hiển thị các phiên đấu giá |
| FR-04 | Chi tiết phiên | Hiển thị thông tin phiên |
| FR-05 | Trả giá | Gửi mức giá mới |
| FR-06 | Kiểm tra giá | Sử dụng gRPC |
| FR-07 | Lưu lượt giá | Lưu lượt trả giá hợp lệ |
| FR-08 | Phát sự kiện | Sử dụng RabbitMQ |
| FR-09 | Cập nhật realtime | Sử dụng SignalR |
| FR-10 | Ghi lịch sử | Sử dụng Audit Worker |
| FR-11 | Lịch sử trả giá | Tra cứu các lượt trả giá |
| FR-12 | Kết thúc phiên | Tự động kết thúc khi hết giờ |
| FR-13 | Kết quả | Xác định người chiến thắng |

## 3. Yêu cầu phi chức năng

- Bảo mật thông tin người dùng.
- Đảm bảo tính nhất quán khi nhiều người trả giá.
- Cập nhật giá theo thời gian thực.
- Đảm bảo lưu trữ lịch sử đấu giá.
- Có khả năng kiểm thử và bảo trì.
- Hạn chế xử lý trùng lặp sự kiện.

## 4. Công nghệ

- C#: Ngôn ngữ lập trình.
- ASP.NET Core: Xây dựng Backend.
- REST API: Giao tiếp HTTP.
- gRPC: Kiểm tra tính hợp lệ của lượt trả giá.
- RabbitMQ: Truyền tải sự kiện.
- SignalR: Cập nhật realtime.
- PostgreSQL: Cơ sở dữ liệu.
- Docker: Quản lý môi trường triển khai.

## 5. Phạm vi không triển khai

- Thanh toán trực tuyến thật.
- Giao hàng.
- Ứng dụng di động.
- Chat trực tuyến.
- Tích hợp ví điện tử.

## 6. Kết quả mong đợi

Xây dựng thành công hệ thống đấu giá trực tuyến
có khả năng tạo phiên, tham gia trả giá, cập nhật
realtime, lưu lịch sử và xác định người chiến thắng.
