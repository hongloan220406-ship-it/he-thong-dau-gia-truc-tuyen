
# ĐẶC TẢ USE CASE
## UC-01: Tham gia trả giá

### 1. Thông tin chung

- Mã Use Case: UC-01
- Tên: Tham gia trả giá
- Tác nhân chính: Người dùng
- Mức độ ưu tiên: Cao

### 2. Điều kiện tiên quyết

- Người dùng đã đăng nhập.
- Phiên đấu giá đang hoạt động.
- Người dùng không phải người tạo phiên.
- Phiên chưa đến thời điểm kết thúc.

### 3. Luồng xử lý chính

1. Người dùng mở chi tiết phiên đấu giá.
2. Hệ thống hiển thị giá hiện tại.
3. Người dùng nhập mức giá muốn trả.
4. Người dùng nhấn nút Gửi giá.
5. Auction API tiếp nhận yêu cầu.
6. Auction API gọi Bid Validation Service
   thông qua gRPC.
7. Dịch vụ kiểm tra tính hợp lệ của mức giá.
8. Auction API kiểm tra trạng thái mới nhất
   và ghi nhận lượt trả giá bằng transaction.
9. Auction API phát sự kiện BidAccepted
   qua RabbitMQ.
10. Auction Hub nhận sự kiện và cập nhật
    giá mới đến các client qua SignalR.
11. Audit Worker nhận sự kiện và lưu lịch sử.
12. Hệ thống thông báo trả giá thành công.

### 4. Luồng ngoại lệ

- Người dùng chưa đăng nhập: Từ chối yêu cầu.
- Phiên đã kết thúc: Từ chối trả giá.
- Giá không hợp lệ: Thông báo lý do.
- Người dùng là người tạo phiên: Từ chối trả giá.
- Dữ liệu thay đổi đồng thời: Kiểm tra lại
  và yêu cầu người dùng gửi mức giá mới.
- Không lưu được giao dịch: Không phát sự kiện
  BidAccepted.

### 5. Điều kiện hậu

- Lượt trả giá hợp lệ được lưu.
- Giá hiện tại được cập nhật.
- Các client theo dõi nhận được thông báo.
- Lịch sử đấu giá được ghi nhận.
