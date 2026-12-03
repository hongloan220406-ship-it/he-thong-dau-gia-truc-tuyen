
# QUY TẮC NGHIỆP VỤ
## Hệ thống đấu giá trực tuyến

| Mã | Quy tắc nghiệp vụ |
|---|---|
| BR-01 | Người dùng phải đăng nhập mới được tạo phiên và trả giá. |
| BR-02 | Người tạo phiên không được tự trả giá cho phiên của mình. |
| BR-03 | Chỉ được trả giá khi phiên đang hoạt động. |
| BR-04 | Không chấp nhận giá thấp hơn giá khởi điểm. |
| BR-05 | Từ lượt trả giá thứ hai trở đi, giá mới phải lớn hơn hoặc bằng giá hiện tại cộng bước giá tối thiểu. |
| BR-06 | Một yêu cầu trả giá chỉ được ghi nhận một lần. |
| BR-07 | Phải kiểm soát giao dịch khi nhiều người trả giá đồng thời. |
| BR-08 | Không nhận lượt trả giá sau thời điểm kết thúc theo đồng hồ máy chủ. |
| BR-09 | Người có lượt trả giá hợp lệ cao nhất khi kết thúc là người chiến thắng. |
| BR-10 | Nếu không có lượt trả giá hợp lệ, phiên kết thúc mà không có người chiến thắng. |

## Giải thích một số quy tắc quan trọng

### BR-05: Bước giá tối thiểu

Ví dụ:
- Giá khởi điểm: 5.000.000 VNĐ.
- Bước giá tối thiểu: 100.000 VNĐ.
- Giá hiện tại: 5.000.000 VNĐ.
- Giá tiếp theo tối thiểu: 5.100.000 VNĐ.

### BR-07: Trả giá đồng thời

Hệ thống phải đảm bảo các lượt trả giá
được xử lý dựa trên trạng thái dữ liệu mới nhất.

Sử dụng transaction và cơ chế kiểm soát
cập nhật đồng thời tại cơ sở dữ liệu.

### BR-08: Thời gian kết thúc

Thời gian được xác định theo đồng hồ máy chủ,
không phụ thuộc đồng hồ trên thiết bị người dùng.

### BR-09: Xác định người chiến thắng

Khi phiên kết thúc, hệ thống xác định
lượt trả giá hợp lệ cao nhất.
