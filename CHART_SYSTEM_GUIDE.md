# HƯỚNG DẪN SỬ DỤNG HỆ THỐNG BIỂU ĐỒ THIẾT BỊ

## 📊 Tổng quan hệ thống

Hệ thống biểu đồ thiết bị PM5320 cung cấp giao diện trực quan để theo dõi và phân tích dữ liệu từ thiết bị Schneider Electric PowerLogic PM5320.

### 🎯 Tính năng chính

- **Biểu đồ real-time**: Hiển thị dữ liệu theo thời gian thực
- **Dashboard tổng quan**: Thống kê và phân tích tổng hợp
- **Đa dạng biểu đồ**: Line chart, Doughnut chart, Bar chart
- **Xuất dữ liệu**: Hỗ trợ xuất dữ liệu dưới nhiều định dạng
- **Responsive**: Tương thích với mọi thiết bị

## 🚀 Các trang biểu đồ

### 1. Trang biểu đồ thiết bị (`/DeviceChart`)
- Biểu đồ dữ liệu chi tiết cho từng thiết bị
- Hiển thị điện áp, dòng điện, công suất, tần số
- Chức năng start/stop monitoring
- Xuất dữ liệu

### 2. Trang Dashboard (`/DashboardChart`)
- Tổng quan hệ thống
- Nhiều biểu đồ cùng lúc
- Thống kê real-time
- Bảng dữ liệu thiết bị

## 📁 Cấu trúc file

```
Pages/
├── DeviceChart.cshtml          # Trang biểu đồ thiết bị
├── DeviceChart.cshtml.cs       # Code-behind
├── DashboardChart.cshtml       # Trang dashboard
└── DashboardChart.cshtml.cs    # Code-behind

Controllers/
└── DeviceChartController.cs    # API Controller

wwwroot/js/
├── device-chart.js            # JavaScript cho biểu đồ thiết bị
└── dashboard-chart.js         # JavaScript cho dashboard
```

## 🔧 API Endpoints

### DeviceChartController

| Method | Endpoint | Mô tả |
|--------|----------|-------|
| GET | `/api/devicechart/devices` | Lấy danh sách thiết bị |
| GET | `/api/devicechart/device/{id}/data` | Lấy dữ liệu thiết bị |
| GET | `/api/devicechart/device/{id}/latest` | Lấy dữ liệu mới nhất |
| GET | `/api/devicechart/device/{id}/statistics` | Thống kê thiết bị |
| POST | `/api/devicechart/device/{id}/export` | Xuất dữ liệu |
| GET | `/api/devicechart/dashboard/statistics` | Thống kê dashboard |

## 🎨 Các loại biểu đồ

### 1. Line Chart (Biểu đồ đường)
- **Mục đích**: Hiển thị dữ liệu theo thời gian
- **Dữ liệu**: Điện áp, dòng điện, công suất, tần số
- **Tính năng**: Real-time, zoom, pan

### 2. Doughnut Chart (Biểu đồ tròn)
- **Mục đích**: Phân bố thiết bị
- **Dữ liệu**: Số lượng thiết bị theo loại
- **Tính năng**: Tương tác, tooltip

### 3. Bar Chart (Biểu đồ cột)
- **Mục đích**: So sánh dữ liệu
- **Dữ liệu**: Thống kê theo thời gian
- **Tính năng**: Responsive, animation

## 📊 Cấu trúc dữ liệu

### Device Data
```json
{
  "id": 1,
  "name": "PM5320-001",
  "voltage": 220.5,
  "current": 10.2,
  "power": 2.25,
  "frequency": 50.0,
  "powerFactor": 0.95,
  "timestamp": "2025-07-22T16:00:00",
  "status": "online"
}
```

### Chart Data
```json
{
  "labels": ["16:00", "16:01", "16:02"],
  "datasets": [
    {
      "label": "Điện áp (V)",
      "data": [220.5, 221.0, 220.8],
      "borderColor": "rgb(75, 192, 192)",
      "backgroundColor": "rgba(75, 192, 192, 0.2)"
    }
  ]
}
```

## 🛠️ Tùy chỉnh

### Thêm loại biểu đồ mới
1. Tạo hàm khởi tạo biểu đồ
2. Thêm vào trang HTML
3. Cập nhật JavaScript

```javascript
function initializeNewChart() {
    const ctx = document.getElementById('newChart').getContext('2d');
    newChart = new Chart(ctx, {
        type: 'line',
        data: { /* cấu hình dữ liệu */ },
        options: { /* cấu hình tùy chọn */ }
    });
}
```

### Thêm API endpoint mới
```csharp
[HttpGet("new-endpoint")]
public async Task<IActionResult> GetNewData()
{
    try
    {
        var data = await _service.GetDataAsync();
        return Ok(data);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { error = ex.Message });
    }
}
```

## 🔄 Real-time Features

### WebSocket Connection
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/pm5320Hub")
    .build();

connection.on("ReceiveDeviceData", (data) => {
    updateDisplayValues(data);
    addDataToChart(data);
});
```

### Auto-refresh
```javascript
setInterval(() => {
    refreshData();
}, 5000); // Cập nhật mỗi 5 giây
```

## 📈 Performance Optimization

### 1. Giới hạn dữ liệu
```javascript
const maxPoints = 50;
if (chart.data.labels.length > maxPoints) {
    chart.data.labels.shift();
    chart.data.datasets.forEach(dataset => {
        dataset.data.shift();
    });
}
```

### 2. Lazy loading
```javascript
async function loadChartData(deviceId, limit = 100) {
    const response = await fetch(`/api/devicechart/device/${deviceId}/data?limit=${limit}`);
    return await response.json();
}
```

### 3. Debouncing
```javascript
let refreshTimeout;
function debouncedRefresh() {
    clearTimeout(refreshTimeout);
    refreshTimeout = setTimeout(refreshData, 1000);
}
```

## 🎯 Sử dụng trong thực tế

### 1. Giám sát hệ thống điện
- Theo dõi điện áp 3 pha
- Giám sát dòng điện tải
- Phát hiện sự cố

### 2. Phân tích hiệu suất
- Tính toán hệ số công suất
- Đánh giá hiệu quả sử dụng điện
- Tối ưu hóa tải

### 3. Báo cáo và xuất dữ liệu
- Báo cáo hàng ngày/tháng
- Xuất dữ liệu cho phân tích
- Lưu trữ lịch sử

## 🔧 Troubleshooting

### Lỗi thường gặp

#### 1. Biểu đồ không hiển thị
```javascript
// Kiểm tra console
console.log('Chart initialization:', chart);
// Kiểm tra dữ liệu
console.log('Chart data:', chart.data);
```

#### 2. Dữ liệu không cập nhật
```javascript
// Kiểm tra API response
fetch('/api/devicechart/devices')
    .then(response => response.json())
    .then(data => console.log('API data:', data));
```

#### 3. Performance issues
```javascript
// Giảm tần suất cập nhật
setInterval(updateChart, 5000); // Thay vì 1000ms
// Giới hạn số điểm dữ liệu
const maxDataPoints = 30;
```

### Debug tools
- Browser Developer Tools
- Network tab để kiểm tra API calls
- Console để xem logs
- Chart.js debug mode

## 📚 Tài liệu tham khảo

- [Chart.js Documentation](https://www.chartjs.org/docs/)
- [SignalR Documentation](https://docs.microsoft.com/en-us/aspnet/core/signalr/)
- [ASP.NET Core API](https://docs.microsoft.com/en-us/aspnet/core/web-api/)

## 🚀 Deployment

### Production Setup
1. Cấu hình database connection
2. Thiết lập logging
3. Cấu hình CORS nếu cần
4. Tối ưu hóa performance

### Monitoring
- Application Insights
- Custom logging
- Performance monitoring
- Error tracking

---

*Tạo bởi: AI Assistant*  
*Ngày: 2025-07-22* 