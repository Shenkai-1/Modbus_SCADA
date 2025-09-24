# Hướng dẫn sử dụng tính năng Cảnh báo (Alarm)

## Tổng quan

Tính năng cảnh báo cho phép hệ thống tự động phát hiện và thông báo khi giá trị của các tham số vượt quá ngưỡng được cấu hình. Hệ thống hỗ trợ cảnh báo thấp (Low Alarm) và cảnh báo cao (High Alarm).

## Các thành phần chính

### 1. Cấu hình cảnh báo
- **Vị trí**: `/admin/DeviceParameters`
- **Quyền**: Chỉ Admin mới có thể cấu hình
- **Các trường cấu hình**:
  - `EnableAlarm`: Bật/tắt cảnh báo cho tham số
  - `LowAlarm`: Ngưỡng cảnh báo thấp
  - `HighAlarm`: Ngưỡng cảnh báo cao
  - `AlarmMessage`: Tin nhắn cảnh báo tùy chỉnh

### 2. Hiển thị cảnh báo
- **Vị trí**: `/Alarms`
- **Quyền**: Tất cả người dùng đã đăng nhập
- **Tính năng**:
  - Xem cảnh báo đang hoạt động
  - Xác nhận cảnh báo (Acknowledge)
  - Xóa cảnh báo (Clear)
  - Lịch sử cảnh báo

## Cách sử dụng

### Bước 1: Cấu hình cảnh báo

1. **Đăng nhập với tài khoản Admin**
2. **Truy cập**: `/admin/DeviceParameters`
3. **Chỉnh sửa tham số**:
   - Click "Sửa" cho tham số muốn cấu hình
   - Bật "Bật cảnh báo"
   - Nhập ngưỡng cảnh báo thấp/cao
   - Nhập tin nhắn cảnh báo (tùy chọn)
   - Click "Lưu"

### Bước 2: Xem cảnh báo

1. **Truy cập**: `/Alarms` từ menu chính
2. **Xem cảnh báo đang hoạt động**:
   - Cảnh báo thấp: Màu đỏ, icon mũi tên xuống
   - Cảnh báo cao: Màu vàng, icon mũi tên lên
3. **Thao tác với cảnh báo**:
   - **Xác nhận**: Click nút ✓ để xác nhận cảnh báo
   - **Xóa**: Click nút ✗ để xóa cảnh báo

### Bước 3: Xem lịch sử cảnh báo

1. **Click "Lịch sử"** trên trang cảnh báo
2. **Chọn khoảng thời gian**:
   - Từ ngày
   - Đến ngày
3. **Click "Tìm kiếm"** để xem lịch sử

## API Endpoints

### Lấy cảnh báo đang hoạt động
```http
GET /api/Alarm/active?deviceId={deviceId}
```

### Lấy lịch sử cảnh báo
```http
GET /api/Alarm/history?fromDate={date}&toDate={date}
```

### Xác nhận cảnh báo
```http
POST /api/Alarm/{alarmId}/acknowledge
```

### Xóa cảnh báo
```http
POST /api/Alarm/{alarmId}/clear
```

### Kiểm tra cảnh báo cho giá trị
```http
POST /api/Alarm/check
Content-Type: application/json

{
  "deviceId": 1,
  "parameterId": 1,
  "value": 25.5
}
```

## Trạng thái cảnh báo

- **Active**: Cảnh báo đang hoạt động
- **Acknowledged**: Cảnh báo đã được xác nhận
- **Cleared**: Cảnh báo đã được xóa

## Loại cảnh báo

- **Low**: Cảnh báo khi giá trị thấp hơn ngưỡng thấp
- **High**: Cảnh báo khi giá trị cao hơn ngưỡng cao

## Tính năng nâng cao

### Auto-refresh
- Trang cảnh báo tự động làm mới mỗi 30 giây
- Cảnh báo mới sẽ xuất hiện ngay lập tức

### Tích hợp với dữ liệu thời gian thực
- Cảnh báo được kiểm tra tự động khi có dữ liệu mới
- Không cần can thiệp thủ công

### Logging
- Tất cả hoạt động cảnh báo được ghi log
- Dễ dàng debug và theo dõi

## Ví dụ cấu hình

### Cảnh báo nhiệt độ
- **Tham số**: Nhiệt độ
- **Ngưỡng thấp**: 15°C
- **Ngưỡng cao**: 35°C
- **Tin nhắn**: "Nhiệt độ vượt ngưỡng cho phép"

### Cảnh báo áp suất
- **Tham số**: Áp suất
- **Ngưỡng thấp**: 0.5 bar
- **Ngưỡng cao**: 10 bar
- **Tin nhắn**: "Áp suất không an toàn"

## Troubleshooting

### Cảnh báo không xuất hiện
1. Kiểm tra cấu hình cảnh báo đã được bật
2. Kiểm tra ngưỡng cảnh báo đã được thiết lập
3. Kiểm tra dữ liệu đang được cập nhật

### Cảnh báo xuất hiện liên tục
1. Kiểm tra giá trị hiện tại có vượt ngưỡng không
2. Xác nhận hoặc xóa cảnh báo cũ
3. Điều chỉnh ngưỡng cảnh báo nếu cần

### Lỗi API
1. Kiểm tra quyền truy cập (đăng nhập)
2. Kiểm tra ID cảnh báo có tồn tại không
3. Xem log để biết chi tiết lỗi

## Bảo mật

- Tất cả API cảnh báo yêu cầu đăng nhập
- Chỉ Admin mới có thể cấu hình cảnh báo
- Tất cả hoạt động được ghi log để audit 