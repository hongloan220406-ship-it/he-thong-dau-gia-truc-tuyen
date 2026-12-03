
# PHÂN TÍCH ĐỀ TÀI
## Hệ thống đấu giá trực tuyến

### 1. Mục tiêu
Xây dựng hệ thống cho phép nhiều người dùng theo dõi
và tham gia trả giá trong cùng một phiên đấu giá.

### 2. Các chức năng chính

1. Tạo phiên đấu giá.
2. Theo dõi phiên đấu giá đang mở.
3. Gửi mức giá mới thông qua REST API.
4. Kiểm tra tính hợp lệ của giá bằng gRPC.
5. Lưu mức giá hợp lệ và phát sự kiện BidAccepted qua RabbitMQ.
6. Auction Hub nhận sự kiện và cập nhật cho client bằng SignalR.
7. Audit Worker lưu lịch sử trả giá và sự kiện kết thúc.
8. Kết thúc phiên và xác định người chiến thắng.

### 3. Các API tối thiểu

| Phương thức | Endpoint | Chức năng |
|---|---|---|
| POST | /auctions | Tạo phiên đấu giá |
| GET | /auctions | Lấy danh sách phiên |
| GET | /auctions/{id} | Xem chi tiết phiên |
| POST | /auctions/{id}/bids | Gửi mức giá |
| GET | /auctions/{id}/bids | Xem lịch sử trả giá |

### 4. Các thành phần kỹ thuật

- Auction API: Tiếp nhận và xử lý yêu cầu.
- Bid Validation Service: Kiểm tra tính hợp lệ của giá bằng gRPC.
- RabbitMQ: Phân phối sự kiện BidAccepted.
- Auction Hub: Cập nhật thông tin cho người dùng bằng SignalR.
- Audit Worker: Ghi nhận lịch sử và sự kiện.
- Database: Lưu dữ liệu hệ thống.

### 5. Dữ liệu tối thiểu

- Thông tin sản phẩm.
- Thời gian bắt đầu và kết thúc.
- Giá hiện tại.
- Người trả giá.
- Lịch sử trả giá.

### 6. Yêu cầu quan trọng

- gRPC phải có thao tác kiểm tra lượt trả giá.
- RabbitMQ phải phân phối sự kiện đến Auction Hub
  và Audit Worker.
- Người dùng phải nhận được cập nhật giá realtime.
- Hệ thống phải lưu được lịch sử đấu giá.
- Phải xác định đúng người chiến thắng khi kết thúc phiên.
