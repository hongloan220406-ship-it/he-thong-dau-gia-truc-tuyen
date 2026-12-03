
# Hệ thống đấu giá trực tuyến

## 1. Giới thiệu dự án

Hệ thống đấu giá trực tuyến cho phép nhiều người
dùng theo dõi và tham gia trả giá trong cùng một
phiên đấu giá.

Hệ thống sử dụng REST API, gRPC, RabbitMQ và
SignalR để xử lý nghiệp vụ, kiểm tra giá, phân phối
sự kiện và cập nhật dữ liệu theo thời gian thực.

## 2. Mục tiêu

- Xây dựng website đấu giá trực tuyến.
- Hỗ trợ nhiều người tham gia cùng một phiên.
- Kiểm tra tính hợp lệ của mức giá.
- Cập nhật giá theo thời gian thực.
- Lưu trữ lịch sử đấu giá.
- Xác định người chiến thắng.

## 3. Công nghệ sử dụng

| Thành phần | Công nghệ |
|---|---|
| Backend | C#, ASP.NET Core |
| Frontend | HTML, CSS, JavaScript |
| Database | PostgreSQL |
| RPC | gRPC |
| Message Broker | RabbitMQ |
| Realtime | SignalR |
| Version Control | Git, GitHub |
| Container | Docker |

## 4. Các thành phần hệ thống

- Auction API
- Bid Validation Service
- Auction Hub
- Audit Worker
- PostgreSQL Database
- RabbitMQ
- Bidder Clients

## 5. Tiến độ thực hiện

- [x] Khởi tạo GitHub Repository
- [x] Cấu hình Git
- [x] Push mã nguồn ban đầu
- [ ] Hoàn thiện phân tích và thiết kế
- [ ] Xây dựng Backend và Database
- [ ] Tích hợp gRPC
- [ ] Tích hợp RabbitMQ
- [ ] Tích hợp SignalR
- [ ] Kiểm thử và hoàn thiện

## 6. Thông tin dự án

Đây là dự án cá nhân phục vụ học tập,
nghiên cứu và thực hành phát triển phần mềm.
