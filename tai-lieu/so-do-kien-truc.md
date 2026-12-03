
# SƠ ĐỒ KIẾN TRÚC HỆ THỐNG

## 1. Các thành phần

1. Bidder Clients: Giao diện người dùng.
2. Auction API: Xử lý yêu cầu đấu giá.
3. Bid Validation Service: Kiểm tra giá bằng gRPC.
4. RabbitMQ: Phân phối sự kiện.
5. Auction Hub: Cập nhật giá qua SignalR.
6. Audit Worker: Lưu lịch sử đấu giá.
7. Database: Lưu trữ dữ liệu.

## 2. Luồng xử lý một lượt trả giá

Bước 1: Người dùng gửi mức giá qua REST API.

Bước 2: Auction API chuyển yêu cầu đến
Bid Validation Service thông qua gRPC.

Bước 3: Dịch vụ kiểm tra tính hợp lệ của mức giá.

Bước 4: Nếu hợp lệ, Auction API ghi nhận lượt trả giá
và phát sự kiện BidAccepted qua RabbitMQ.

Bước 5: RabbitMQ phân phối sự kiện đến Auction Hub
và Audit Worker thông qua các queue riêng.

Bước 6: Auction Hub cập nhật mức giá mới cho các client
thông qua SignalR.

Bước 7: Audit Worker ghi nhận lịch sử đấu giá.
