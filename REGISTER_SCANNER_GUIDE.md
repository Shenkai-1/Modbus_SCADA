# HƯỚNG DẪN SỬ DỤNG REGISTER SCANNER

## 📋 Tổng quan

Bộ công cụ quét register cho thiết bị Schneider Electric PowerLogic PM5320 bao gồm 3 file chính:

### 1. `ScanRegisters.py` - Quét cơ bản
- Quét các dải register phổ biến
- Tạo báo cáo TXT đơn giản
- Phân loại register theo loại dữ liệu

### 2. `DebugScanRegisters.py` - Quét debug
- Quét từng register một cách chi tiết
- Hiển thị thông tin debug đầy đủ
- Phù hợp để kiểm tra lỗi kết nối

### 3. `AdvancedRegisterScanner.py` - Quét nâng cao
- Quét với nhiều tùy chọn
- Tạo báo cáo đa định dạng (TXT, JSON, CSV)
- Loại bỏ trùng lặp tự động
- Phân tích chi tiết

## 🚀 Cách sử dụng

### Cài đặt thư viện
```bash
pip install pymodbus
```

### Chạy quét cơ bản
```bash
python ScanRegisters.py
```

### Chạy quét debug
```bash
python DebugScanRegisters.py
```

### Chạy quét nâng cao
```bash
python AdvancedRegisterScanner.py
```

## ⚙️ Cấu hình

### Thay đổi địa chỉ thiết bị
Mở file và sửa các thông số:
```python
IP = "192.168.1.107"  # Địa chỉ IP thiết bị
PORT = 502             # Port Modbus
SLAVE_ID = 255         # Slave ID
```

### Thay đổi dải quét
Trong `AdvancedRegisterScanner.py`, sửa phần `scan_configs`:
```python
scan_configs = [
    {"start": 3000, "end": 3100, "step": 1, "name": "Dải chính"},
    {"start": 3001, "end": 3097, "step": 1, "name": "Dải theo tài liệu"},
    {"start": 3050, "end": 3100, "step": 1, "name": "Dải công suất"},
]
```

## 📊 Kết quả

### File báo cáo TXT
- Báo cáo chi tiết theo nhóm register
- Thống kê tổng quan
- Thông tin kỹ thuật

### File báo cáo JSON
- Dữ liệu có cấu trúc
- Dễ dàng xử lý bằng code
- Bao gồm metadata đầy đủ

### File báo cáo CSV
- Dữ liệu dạng bảng
- Dễ dàng import vào Excel
- Phù hợp để phân tích

## 🔍 Phân loại register

Hệ thống tự động phân loại register theo giá trị:

| Loại | Phạm vi | Đơn vị | Mô tả |
|------|---------|--------|-------|
| Voltage | 0-1000 | V | Điện áp |
| Current | 0-2000 | A | Dòng điện |
| Frequency | 42-70 | Hz | Tần số |
| Power | ≤100000 | kW | Công suất |
| Power Factor | -1.0 đến 1.0 hoặc 0-2.0 | - | Hệ số công suất |
| General | Khác | - | Register khác |

## 🛠️ Tùy chỉnh nâng cao

### Thêm loại register mới
Trong hàm `classify_register_value()`:
```python
def classify_register_value(value):
    if 0 <= value <= 1000:
        return "voltage"
    elif 42 <= value <= 70:
        return "frequency"
    # Thêm điều kiện mới ở đây
    elif your_condition:
        return "your_type"
```

### Thêm đơn vị mới
Trong hàm `get_unit_for_type()`:
```python
def get_unit_for_type(register_type):
    units = {
        "voltage": "V",
        "current": "A",
        "your_type": "your_unit"
    }
    return units.get(register_type, "-")
```

## 🔧 Xử lý lỗi thường gặp

### Lỗi kết nối
```
❌ Không thể kết nối tới thiết bị Modbus tại 192.168.1.107:502.
```
**Giải pháp:**
- Kiểm tra địa chỉ IP và port
- Kiểm tra kết nối mạng
- Kiểm tra thiết bị có hoạt động không

### Lỗi import pymodbus
```
ModuleNotFoundError: No module named 'pymodbus'
```
**Giải pháp:**
```bash
pip install pymodbus
```

### Lỗi tham số unit
```
ModbusClientMixin.read_holding_registers() got an unexpected keyword argument 'unit'
```
**Giải pháp:**
- Sử dụng `slave` thay vì `unit` trong phiên bản pymodbus mới

## 📈 Ví dụ kết quả

### Kết quả quét thành công
```
🎉 Tổng cộng tìm thấy 44 register có dữ liệu!
📊 TÓM TẮT KẾT QUẢ:
• Voltage: 31 register
• Power_Factor: 10 register
• Power: 2 register
• General: 1 register
```

### File báo cáo được tạo
```
✅ Đã tạo báo cáo TXT: register_scan_report_20250722_160123.txt
✅ Đã tạo báo cáo JSON: register_scan_data_20250722_160123.json
✅ Đã tạo báo cáo CSV: register_scan_data_20250722_160123.csv
```

## 🎯 Mục đích sử dụng

1. **Khám phá register**: Tìm hiểu các register có sẵn trên thiết bị
2. **Phân tích dữ liệu**: Xác định loại dữ liệu và đơn vị đo
3. **Tối ưu hóa**: Chọn register phù hợp cho ứng dụng
4. **Bảo trì**: Kiểm tra trạng thái thiết bị
5. **Phát triển**: Tích hợp vào hệ thống SCADA

## 📞 Hỗ trợ

Nếu gặp vấn đề, hãy:
1. Chạy `DebugScanRegisters.py` để xem thông tin chi tiết
2. Kiểm tra cấu hình mạng và thiết bị
3. Xem log lỗi để xác định nguyên nhân
4. Tham khảo tài liệu Modbus TCP

---
*Tạo bởi: AI Assistant*  
*Ngày: 2025-07-22* 