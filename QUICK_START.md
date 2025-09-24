# 🚀 HƯỚNG DẪN NHANH - MODBUS RS485

## 📋 Các bước thực hiện:

### 1. Chạy script đơn giản (Khuyến nghị)
```bash
python simple_modbus_fixed.py
```

### 2. Hoặc sử dụng file batch (Windows)
```bash
run_simple_modbus.bat
```

### 3. Cài đặt dependencies (nếu cần)
```bash
pip install pymodbus pyserial
```

## 🔧 Nếu gặp lỗi:

### Lỗi "ModuleNotFoundError: No module named 'pymodbus'"
```bash
pip install pymodbus pyserial
```

### Lỗi "ModbusSerialClient.__init__() got an unexpected keyword argument 'method'"
- Đã được sửa trong script `simple_modbus_fixed.py`
- Sử dụng cú pháp mới không có tham số `method`

### Lỗi kết nối COM12
- Kiểm tra thiết bị USB-to-RS485 đã được kết nối
- Kiểm tra driver đã được cài đặt
- Thử cổng COM khác (COM1, COM2, COM3...)

### Lỗi "Access denied" cho cổng COM
- Chạy Command Prompt với quyền Administrator
- Kiểm tra không có ứng dụng nào đang sử dụng cổng COM

## 📊 Cấu hình thiết bị:

- **Port**: COM12
- **Baudrate**: 19200
- **Slave ID**: 128
- **Data bits**: 8
- **Parity**: None
- **Stop bits**: 1

## 🎯 Kết quả mong đợi:

```
✅ Import pymodbus thành công
✅ Kết nối thành công!
✅ Register 3001: 0.3153
✅ Điện áp L1-N: 230.6615
✅ Dòng điện pha A: 0.4728
✅ Công suất tác dụng tổng: 0.0175
✅ Tần số hệ thống: 0.2188
🎉 Kết nối Modbus hoạt động tốt!
```

## 📞 Hỗ trợ:

Nếu gặp vấn đề, hãy:
1. Chạy `python simple_modbus_fixed.py` để xem lỗi chi tiết
2. Kiểm tra kết nối vật lý
3. Kiểm tra cấu hình thiết bị PM5320
4. Thử cổng COM khác nếu COM12 không hoạt động 