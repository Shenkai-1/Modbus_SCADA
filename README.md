# Modbus Register Scanner

Bộ công cụ dò tìm và phân tích register Modbus RTU qua cổng RS485.

## 📋 Mô tả

Các script này giúp bạn:
- Dò tìm các register có dữ liệu trên thiết bị Modbus
- Phân tích và hiển thị dữ liệu register
- Lưu kết quả vào file để phân tích sau

## 🔧 Cấu hình

- **Cổng:** COM12
- **Baudrate:** 19200
- **Slave ID:** 128
- **Data bits:** 8
- **Parity:** None
- **Stop bits:** 1

## 📦 Cài đặt

### 1. Cài đặt thư viện Python

```bash
pip install pymodbus pyserial
```

### 2. Kiểm tra cổng COM

Trên Windows, kiểm tra Device Manager để xem cổng COM12 có tồn tại không.

## 🚀 Sử dụng

### 1. Script dò nhanh (Quick Scan)

```bash
python quick_scan.py
```

**Tính năng:**
- Dò nhanh các register phổ biến
- Hiển thị kết quả ngay lập tức
- Thử chuyển đổi sang float32
- Thời gian chạy ngắn

### 2. Script dò toàn diện (Full Scan)

```bash
python scan_modbus_registers.py
```

**Tính năng:**
- Dò toàn bộ các dải register phổ biến
- Phân tích dữ liệu chi tiết
- Lưu kết quả vào file
- Thống kê và báo cáo

### 3. Script test kết nối

```bash
python test_connection.py
```

**Tính năng:**
- Test kết nối cơ bản
- Kiểm tra các register cụ thể
- Xác nhận cấu hình

## 📊 Kết quả

### Output mẫu:

```
🚀 QUICK MODBUS SCANNER
========================================
Cấu hình: COM12, 19200 baud, Slave ID 128
========================================
✅ Kết nối thành công!

🔍 DÒ REGISTER:
--------------------------------------------------
✅ Register 3001 (Addr 3001): 12345
✅ Điện áp L1-N (Addr 3035): 220
✅ Dòng điện pha A (Addr 3041): 15
✅ Công suất tác dụng tổng (Addr 3057): 3300

📊 KẾT QUẢ: Tìm thấy 4 register có dữ liệu

📋 DANH SÁCH REGISTER CÓ DỮ LIỆU:
------------------------------------------------------------
Register  3001:  12345 - Register 3001
Register  3035:    220 - Điện áp L1-N
Register  3041:     15 - Dòng điện pha A
Register  3057:   3300 - Công suất tác dụng tổng
```

## 🔍 Các dải register được dò

### Script dò toàn diện dò các dải:

1. **Register 1-100:** Register cơ bản
2. **Register 1000-1100:** Register 1000 series
3. **Register 3000-3100:** Register 3000 series (thường dùng cho điện)
4. **Register 4000-4100:** Register 4000 series
5. **Register 5000-5100:** Register 5000 series
6. **Register 6000-6100:** Register 6000 series
7. **Register 10000-10100:** Register 10000 series
8. **Register 30000-30100:** Register 30000 series
9. **Register 40000-40100:** Register 40000 series

## 📁 File output

Script dò toàn diện sẽ tạo file với tên:
```
modbus_registers_[timestamp].txt
```

Nội dung file bao gồm:
- Thời gian dò
- Cấu hình thiết bị
- Danh sách register có dữ liệu

## ⚠️ Lưu ý

1. **Quyền truy cập:** Đảm bảo có quyền truy cập cổng COM
2. **Driver:** Cài đặt driver USB-to-RS485 nếu cần
3. **Kết nối vật lý:** Kiểm tra cáp kết nối
4. **Slave ID:** Xác nhận Slave ID của thiết bị
5. **Timeout:** Có thể mất thời gian nếu thiết bị chậm

## 🔧 Troubleshooting

### Lỗi kết nối:
1. Kiểm tra cổng COM có tồn tại không
2. Kiểm tra thiết bị có được kết nối không
3. Kiểm tra cấu hình baudrate và slave ID
4. Kiểm tra quyền truy cập cổng COM

### Không tìm thấy register:
1. Kiểm tra Slave ID có đúng không
2. Thử các địa chỉ register khác
3. Kiểm tra thiết bị có hỗ trợ Holding Registers không
4. Kiểm tra cấu hình Modbus của thiết bị

## 📞 Hỗ trợ

Nếu gặp vấn đề, hãy kiểm tra:
1. Log lỗi trong console
2. Cấu hình thiết bị Modbus
3. Kết nối vật lý
4. Driver và thư viện Python