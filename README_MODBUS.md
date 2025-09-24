# 🚀 MODBUS RS485 READER - PM5320

Script Python để đọc register của thiết bị Modbus RS485 PM5320 với cấu hình:
- **Port**: COM12
- **Baudrate**: 19200
- **Slave ID**: 128
- **Protocol**: Modbus RTU

## 📋 Yêu cầu hệ thống

- Python 3.7+
- Windows/Linux/MacOS
- Cổng COM12 (hoặc cổng COM khác)
- Thiết bị PM5320 được kết nối qua RS485

## 🔧 Cài đặt

1. **Cài đặt Python dependencies:**
```bash
pip install -r requirements.txt
```

2. **Hoặc cài đặt thủ công:**
```bash
pip install pymodbus>=3.5.0
pip install pyserial>=3.5
```

## 🚀 Sử dụng

### 1. Test kết nối nhanh
```bash
python simple_modbus_test.py
```

### 2. Sử dụng script chính
```bash
python modbus_rs485_reader.py
```

## 📊 Các chức năng chính

### Script chính (`modbus_rs485_reader.py`)

1. **Đọc tất cả register**: Đọc tất cả các register đã định nghĩa
2. **Đọc register cụ thể**: Chọn register cần đọc
3. **Giám sát liên tục**: Theo dõi dữ liệu theo thời gian thực
4. **Thoát**: Kết thúc chương trình

### Script test (`simple_modbus_test.py`)

- Test kết nối nhanh
- Đọc 6 register quan trọng
- Hiển thị kết quả và lỗi

## 📋 Danh sách Register

### ĐIỆN ÁP (VOLTAGE)
- `voltage_l1_n` (3035): Điện áp L1-N (V)
- `voltage_l2_n` (3037): Điện áp L2-N (V)  
- `voltage_l3_n` (3039): Điện áp L3-N (V)

### DÒNG ĐIỆN (CURRENT)
- `current_l1` (3041): Dòng điện pha A (A)
- `current_l2` (3043): Dòng điện pha B (A)
- `current_l3` (3045): Dòng điện pha C (A)
- `current_neutral` (3047): Dòng điện trung tính (A)

### CÔNG SUẤT (POWER)
- `active_power_a` (3051): Công suất tác dụng pha A (kW)
- `active_power_b` (3053): Công suất tác dụng pha B (kW)
- `active_power_c` (3055): Công suất tác dụng pha C (kW)
- `active_power_total` (3057): Công suất tác dụng tổng (kW)

### CÔNG SUẤT PHẢN KHÁNG
- `reactive_power_a` (3059): Công suất phản kháng pha A (kVAr)
- `reactive_power_b` (3061): Công suất phản kháng pha B (kVAr)
- `reactive_power_c` (3063): Công suất phản kháng pha C (kVAr)

### CÔNG SUẤT BIỂU KIẾN
- `apparent_power_a` (3067): Công suất biểu kiến pha A (kVA)

### HỆ SỐ CÔNG SUẤT
- `power_factor_b` (3077): Hệ số công suất pha B
- `power_factor_total` (3081): Hệ số công suất tổng

### TẦN SỐ
- `frequency` (3089): Tần số hệ thống (Hz)

### CÁC REGISTER KHÁC
- `register_3001` (3001): Register 3001
- `register_3003` (3003): Register 3003
- `register_3009` (3009): Register 3009
- `register_3011` (3011): Register 3011
- `register_3013` (3013): Register 3013
- `register_3015` (3015): Register 3015

## 🔧 Cấu hình

### Thay đổi cấu hình trong code:

```python
reader = PM5320ModbusReader(
    port='COM12',        # Thay đổi cổng COM
    baudrate=19200,      # Thay đổi baudrate
    slave_id=128         # Thay đổi Slave ID
)
```

### Thông số kỹ thuật:
- **Protocol**: Modbus RTU
- **Data Type**: Float32 (2 registers)
- **Byte Order**: Big Endian
- **Timeout**: 3 giây
- **Retries**: 3 lần

## 🚨 Xử lý lỗi

### Lỗi kết nối:
1. Kiểm tra cổng COM có tồn tại không
2. Kiểm tra thiết bị có được kết nối không
3. Kiểm tra cấu hình baudrate và slave ID
4. Kiểm tra quyền truy cập cổng COM

### Lỗi đọc register:
1. Kiểm tra địa chỉ register có đúng không
2. Kiểm tra slave ID có đúng không
3. Kiểm tra kết nối vật lý

## 📝 Ví dụ sử dụng

### Đọc register cụ thể:
```python
from modbus_rs485_reader import PM5320ModbusReader

reader = PM5320ModbusReader()
if reader.connect():
    # Đọc điện áp và dòng điện
    results = reader.read_specific_registers([
        'voltage_l1_n', 'voltage_l2_n', 'voltage_l3_n',
        'current_l1', 'current_l2', 'current_l3'
    ])
    reader.disconnect()
```

### Giám sát liên tục:
```python
reader = PM5320ModbusReader()
if reader.connect():
    # Giám sát mỗi 5 giây trong 60 giây
    reader.continuous_monitoring(interval=5, duration=60)
    reader.disconnect()
```

## 📊 Output mẫu

```
🚀 KHỞI ĐỘNG MODBUS RS485 READER
==================================================
✅ Đã kết nối thành công đến COM12
📊 Cấu hình: Baud=19200, Slave ID=128

📊 ĐỌC DỮ LIỆU TỪ THIẾT BỊ PM5320
⏰ Thời gian: 2025-07-24 10:30:15
================================================================================
📍 Điện áp L1-N: 230.6615 V
📍 Điện áp L2-N: 229.8678 V
📍 Điện áp L3-N: 230.5438 V
📍 Dòng điện pha A: 0.4728 A
📍 Dòng điện pha B: 0.3821 A
📍 Dòng điện pha C: 0.0907 A
📍 Công suất tác dụng tổng: 0.0175 kW
📍 Tần số hệ thống: 0.2188 Hz
```

## 🤝 Đóng góp

Nếu bạn muốn đóng góp hoặc báo cáo lỗi, vui lòng tạo issue hoặc pull request.

## 📄 License

Script này được phát hành dưới giấy phép MIT. 