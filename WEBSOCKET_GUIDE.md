# WebSocket Real-time Solution cho PM5320 Manager

## 🚀 **Tổng quan**

Đã implement WebSocket solution sử dụng SignalR để hiển thị dữ liệu PM5320 real-time mà không cần reload trang.

## 🔧 **Kiến trúc**

```
PM5320 Device → PM5320Service → PM5320RealtimeService → SignalR Hub → Browser (JavaScript)
              ↓
         SQLite Database
```

## 📋 **Components đã tạo**

### **1. SignalR Hub (`Hubs/PM5320Hub.cs`)**
- **Chức năng**: Quản lý WebSocket connections
- **Features**:
  - Group management (theo device ID)
  - Broadcasting data to clients
  - Connection status tracking
  - Alert system

### **2. Background Service (`Services/PM5320RealtimeService.cs`)**
- **Chức năng**: Đọc dữ liệu PM5320 liên tục và push qua SignalR
- **Features**:
  - Auto-polling mỗi 5 giây
  - Data validation
  - Error handling
  - Database saving

### **3. Frontend JavaScript (trong `Pages/Index.cshtml`)**
- **Chức năng**: Nhận dữ liệu real-time và cập nhật UI
- **Features**:
  - Auto-reconnect
  - Real-time UI updates
  - Connection status indicator
  - Alert notifications

## 🎯 **Cách hoạt động**

### **1. Khi khởi chạy ứng dụng:**
```
1. PM5320RealtimeService starts
2. SignalR Hub is configured
3. Browser connects to SignalR hub
4. Background service polls PM5320 every 5 seconds
5. Data is broadcasted to all connected clients
```

### **2. Data flow:**
```
PM5320 Device → Read Data → Validate → Save to DB → Broadcast via SignalR → Update UI
```

### **3. Real-time events:**
- **AllDevicesDataUpdated**: Dữ liệu tất cả thiết bị
- **DeviceDataUpdated**: Dữ liệu thiết bị cụ thể
- **ConnectionStatusChanged**: Trạng thái kết nối thay đổi
- **AlertReceived**: Cảnh báo/thông báo

## 🛠 **Cấu hình**

### **Program.cs có thêm:**
```csharp
// Add SignalR
builder.Services.AddSignalR();

// Add Background Service
builder.Services.AddHostedService<PM5320RealtimeService>();

// Map SignalR Hub
app.MapHub<PM5320Hub>("/pm5320hub");
```

### **Package đã thêm:**
```xml
<PackageReference Include="Microsoft.AspNetCore.SignalR" Version="1.1.0" />
```

## 🔍 **Testing WebSocket**

### **1. Kiểm tra connection:**
- Mở Developer Tools (F12)
- Vào tab Console
- Xem log: `SignalR Connected` hoặc `SignalR Connection Error`

### **2. Kiểm tra data:**
- Console sẽ hiển thị: `Received devices data: [...]`
- UI sẽ cập nhật real-time không cần reload

### **3. Status indicator:**
- Góc trên bên phải có hiển thị trạng thái SignalR
- Xanh: Connected
- Đỏ: Disconnected

## 🎨 **UI Features**

### **Real-time updates:**
- ✅ Điện áp L1-N
- ✅ Tần số
- ✅ Dòng điện pha A
- ✅ Công suất tác dụng pha A
- ✅ Hệ số công suất pha A
- ✅ Trạng thái kết nối
- ✅ Thời gian cập nhật cuối

### **Visual effects:**
- Progress bars tự động cập nhật
- Connection status badges
- Alert notifications
- Smooth transitions

## 📊 **Performance**

### **Optimizations:**
- **Polling interval**: 5 giây (có thể điều chỉnh)
- **Data validation**: Chỉ broadcast dữ liệu hợp lệ
- **Error handling**: Retry mechanism
- **Database**: Bulk insert readings

### **Monitoring:**
- Console logs cho debugging
- Connection status indicator
- Error alerts

## 🔧 **Customization**

### **Thay đổi polling interval:**
```csharp
// Trong PM5320RealtimeService.cs
private readonly TimeSpan _updateInterval = TimeSpan.FromSeconds(10); // 10 giây
```

### **Thêm parameters mới:**
```csharp
// Trong ReadDeviceData method
case "NEW_PARAMETER_CODE":
    parameterValue.Value = pm5320Data.NewValue;
    break;
```

### **Thêm alerts:**
```csharp
await _hubContext.BroadcastAlert("warning", "Giá trị vượt ngưỡng", deviceId);
```

## 🚀 **Cách sử dụng**

### **1. Khởi chạy:**
```bash
dotnet run
```

### **2. Truy cập:**
```
https://localhost:5001
```

### **3. Kiểm tra:**
- Trang sẽ tự động connect tới SignalR
- Dữ liệu sẽ cập nhật real-time
- Không cần reload trang

## 🐛 **Troubleshooting**

### **Nếu SignalR không connect:**
1. Kiểm tra console logs
2. Verify PM5320RealtimeService đang chạy
3. Kiểm tra firewall/antivirus
4. Thử reload trang

### **Nếu không có dữ liệu:**
1. Kiểm tra PM5320Service configuration
2. Verify database có thiết bị active
3. Check background service logs

### **Common issues:**
- **Browser cache**: Ctrl+F5 để hard refresh
- **Network issues**: Kiểm tra kết nối
- **Service errors**: Xem logs trong console

## 📝 **Logs để theo dõi**

```
PM5320 Realtime Service started
SignalR Connected
Client connected: [ConnectionId]
Received devices data: [Data]
Error reading data from device [DeviceName]
```

## 🎉 **Kết quả**

✅ **Real-time data updates** - Không cần reload trang
✅ **WebSocket connection** - Stable và auto-reconnect
✅ **Performance optimization** - Chỉ update khi có thay đổi
✅ **Error handling** - Graceful error recovery
✅ **User experience** - Smooth và responsive

Giờ trang web sẽ hiển thị dữ liệu PM5320 real-time qua WebSocket! 🚀 