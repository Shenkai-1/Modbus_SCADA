# Hướng dẫn kết nối thiết bị PM5320 thực tế

## 🔧 **Thay đổi mới nhất**

Ứng dụng đã được cập nhật để **đọc dữ liệu thực tế** từ thiết bị PM5320 thay vì mô phỏng:

### ✅ **Implementation mới:**
- **Modbus TCP thô**: Sử dụng TcpClient để implement protocol Modbus TCP theo chuẩn
- **Thử nhiều địa chỉ**: Thử offset 0, -1, +1 như trong code Python gốc
- **Thử cả 2 function code**: FC03 (Holding Registers) và FC04 (Input Registers)  
- **Xử lý byte order**: Big endian, little endian, modbus swapped
- **Validate dữ liệu**: Kiểm tra phạm vi hợp lý cho từng loại measurement
- **Logging chi tiết**: Debug log để troubleshoot

## 🎯 **Cách kết nối với thiết bị thật**

### **1. Chuẩn bị thiết bị PM5320:**
```
- Kết nối thiết bị vào mạng Ethernet
- Cấu hình địa chỉ IP cho thiết bị (ví dụ: 192.168.1.51)
- Đảm bảo Modbus TCP được enable
- Kiểm tra Slave ID (thường là 255 hoặc 1)
```

### **2. Cấu hình ứng dụng:**
1. Mở ứng dụng tại `https://localhost:5001`
2. Click "Cấu hình"
3. Chọn "Modbus TCP/IP"
4. Nhập:
   - **Địa chỉ IP**: IP của thiết bị PM5320
   - **Cổng**: 502 (chuẩn Modbus TCP)
   - **Slave ID**: 255 (hoặc theo cấu hình thiết bị)
   - **Timeout**: 5000ms
5. Click "Test kết nối" để kiểm tra
6. Click "Lưu cấu hình" nếu test thành công

### **3. Xem dữ liệu real-time:**
- Quay lại trang chính
- Dữ liệu sẽ hiển thị các giá trị thực từ thiết bị:
  - **Điện áp L1-N** (V) - Address 3035
  - **Tần số** (Hz) - Address 3109  
  - **Dòng điện pha A** (A) - Address 2999
  - **Công suất tác dụng pha A** (kW) - Address 3053
  - **Hệ số công suất pha A** - Address 3077

## 🔍 **Troubleshooting**

### **Nếu không kết nối được:**
1. **Kiểm tra mạng:**
   ```bash
   ping 192.168.1.51
   telnet 192.168.1.51 502
   ```

2. **Kiểm tra địa chỉ IP thiết bị:**
   - Xem manual thiết bị để biết IP mặc định
   - Sử dụng Schneider software để scan và cấu hình IP

3. **Kiểm tra Slave ID:**
   - Thử các giá trị: 1, 247, 255
   - Xem cấu hình thiết bị

### **Nếu kết nối được nhưng đọc sai dữ liệu:**
1. **Check logs:** Xem debug logs trong console để biết:
   - Address nào đọc được
   - Byte order nào được sử dụng
   - Giá trị raw từ registers

2. **Thử địa chỉ khác:** Thiết bị có thể dùng địa chỉ khác với manual

### **Log examples:**
```
✅ Đọc thành công Điện áp L1-N = 230.45 tại địa chỉ 3035
⚠️ Giá trị không hợp lệ cho Tần số: 1.5E+38 tại địa chỉ 3109  
❌ Lỗi khi đọc Dòng điện pha A tại địa chỉ 2998: Exception of type...
```

## 📋 **Thông số kỹ thuật**

### **Địa chỉ Modbus registers:**
| Tham số | Address | Function Code | Data Type |
|---------|---------|---------------|-----------|
| Điện áp L1-N | 3035 | FC03/FC04 | Float32 |
| Tần số | 3109 | FC03/FC04 | Float32 |
| Dòng điện pha A | 2999 | FC03/FC04 | Float32 |
| Công suất pha A | 3053 | FC03/FC04 | Float32 |
| Hệ số công suất A | 3077 | FC03/FC04 | Float32 |

### **Phạm vi validation:**
- **Điện áp**: 0 - 1000V
- **Tần số**: 42 - 70Hz
- **Dòng điện**: 0 - 2000A  
- **Công suất**: ±100,000kW
- **Hệ số công suất**: -1.0 to 1.0 hoặc 0 to 2.0

## 🛠 **Development notes**

### **Code thay đổi chính:**
- Loại bỏ mô phỏng random data
- Implement Modbus TCP protocol từ đầu
- Thêm retry logic với multiple offsets
- Thêm byte order detection
- Thêm comprehensive validation

### **Architecture:**
```
TcpClient -> Raw Modbus TCP -> Register parsing -> Float32 conversion -> Validation -> Display
```

### **Next steps:**
- Implement BACnet/IP protocol
- Add data logging và historical data
- Add alarm/threshold monitoring
- Support multiple PM5320 devices 