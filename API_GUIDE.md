# 📖 API GUIDE – PM5320Manager

## 1. Xác thực (Authentication)
### Đăng nhập
- **POST** `/api/Auth/login`
- **Body:**
```json
{
  "username": "tên đăng nhập",
  "password": "mật khẩu"
}
```
- **Trả về:**
```json
{
  "token": "JWT token"
}
```

### Đăng ký
- **POST** `/api/Auth/register`
- **Body:**
```json
{
  "username": "tên đăng nhập",
  "password": "mật khẩu",
  "email": "email",
  "firstName": "Họ",
  "lastName": "Tên"
}
```
- **Trả về:**
```json
{
  "message": "Đăng ký thành công"
}
```

---

## 2. Quản lý thiết bị (Device Management)
### Lấy danh sách thiết bị
- **GET** `/api/Devices`

### Lấy thông tin 1 thiết bị
- **GET** `/api/Devices/{id}`

### Thêm thiết bị
- **POST** `/api/Devices`
- **Body:** `{ "name": "...", "ipAddress": "...", "port": 502, ... }`

### Cập nhật thiết bị
- **PUT** `/api/Devices/{id}`

### Xóa thiết bị
- **DELETE** `/api/Devices/{id}`

---

## 3. Kiểm tra kết nối thiết bị (Test Connection)
### Test kết nối
- **POST** `/api/DeviceConnection/test/{deviceId}`
- **Body:** `{ "deviceId": 1 }`
- **Trả về:** `{ "isConnected": true/false, "errorMessage": "..." }`

### Test kết nối với cấu hình tùy chỉnh
- **POST** `/api/DeviceConnection/test-custom`
- **Body:** `{ "ipAddress": "...", "port": 502, ... }`

### Cập nhật cấu hình thiết bị
- **PUT** `/api/DeviceConnection/config/{deviceId}`
- **Body:** `{ "ipAddress": "...", "port": 502, ... }`

### Lấy trạng thái kết nối tất cả thiết bị
- **GET** `/api/DeviceConnection/status`

---

## 4. Đọc dữ liệu thiết bị (Device Readings)
### Lấy dữ liệu hiện tại của thiết bị
- **GET** `/api/DeviceReadings/current/{deviceId}`
- **Trả về:**
```json
{
  "deviceId": 1,
  "isConnected": true,
  "parameters": [
    {
      "parameterId": 1,
      "name": "Voltage L1-N",
      "value": 220.5,
      "unit": "V",
      "readingTime": "2024-07-14T08:16:24.628378",
      "isValid": true,
      "errorMessage": null
    }
  ]
}
```

### Lấy lịch sử đọc của 1 thông số
- **GET** `/api/DeviceReadings/history/{deviceId}/{parameterId}?from=2024-07-01&to=2024-07-14`

### Lấy tổng hợp (summary) readings
- **GET** `/api/DeviceReadings/summary/{deviceId}/{parameterId}?from=2024-07-01&to=2024-07-14`
- **Trả về:** Min, Max, Avg, Count

### Test đọc thanh ghi Modbus bất kỳ
- **POST** `/api/DeviceReadings/test-register`
- **Body:**
```json
{
  "deviceId": 1,
  "registerAddress": 3109,
  "functionCode": 3,
  "dataType": "float32"
}
```
- **Trả về:**
```json
{
  "success": true,
  "value": 49.98,
  "rawRegisters": [16968, 0],
  "errorMessage": null
}
```

---

## 5. Quản lý thông số thiết bị (Device Parameters)
### Lấy danh sách thông số
- **GET** `/api/DeviceParameters`

### Thêm thông số
- **POST** `/api/DeviceParameters`
- **Body:** `{ "name": "...", "code": "...", ... }`

---

## 🔒 Lưu ý
- Các API cần xác thực sẽ yêu cầu header:
  `Authorization: Bearer <token>`
- Nếu gặp lỗi, API sẽ trả về mã lỗi và thông báo chi tiết.

---

## 📞 Hỗ trợ
- Email: support@pm5320manager.com
- Tài liệu: https://github.com/pm5320manager/docs 