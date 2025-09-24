# Hướng dẫn sử dụng trang quản trị (Admin)

## Tổng quan

Hệ thống PM5320 Manager cung cấp các trang quản trị để quản lý toàn bộ hệ thống. Các trang này chỉ có thể truy cập bởi người dùng có vai trò "Admin".

## Truy cập trang quản trị

1. Đăng nhập vào hệ thống với tài khoản Admin
2. Truy cập: `http://localhost:5000/admin`
3. Hoặc truy cập trực tiếp các trang con:
   - `/admin/Areas` - Quản lý khu vực
   - `/admin/Devices` - Quản lý thiết bị
   - `/admin/DeviceParameters` - Quản lý tham số
   - `/admin/DeviceReadings` - Quản lý dữ liệu đọc

## Các trang quản trị

### 1. Quản lý khu vực (`/admin/Areas`)

**Chức năng:**
- Xem danh sách tất cả khu vực
- Thêm khu vực mới
- Chỉnh sửa thông tin khu vực
- Xóa khu vực (chỉ khi không có thiết bị nào thuộc khu vực đó)

**Thông tin khu vực:**
- Tên khu vực (bắt buộc)
- Mô tả (tùy chọn)
- Trạng thái hoạt động
- Số thiết bị thuộc khu vực

### 2. Quản lý thiết bị (`/admin/Devices`)

**Chức năng:**
- Xem danh sách tất cả thiết bị
- Thêm thiết bị mới
- Chỉnh sửa cấu hình thiết bị
- Xóa thiết bị (sẽ xóa cả dữ liệu đọc)

**Thông tin thiết bị:**
- Tên thiết bị (bắt buộc)
- IP Address (bắt buộc)
- Port (mặc định: 502)
- Slave ID (mặc định: 255)
- Protocol (Modbus TCP/RTU)
- Khu vực (tùy chọn)
- Mô tả (tùy chọn)
- Trạng thái hoạt động

### 3. Quản lý tham số thiết bị (`/admin/DeviceParameters`)

**Chức năng:**
- Xem danh sách tất cả tham số
- Thêm tham số mới
- Chỉnh sửa cấu hình tham số
- Xóa tham số (sẽ xóa cả dữ liệu đọc)

**Thông tin tham số:**
- Tên tham số (bắt buộc)
- Mã tham số (bắt buộc)
- Địa chỉ thanh ghi (bắt buộc)
- Kiểu dữ liệu (Float32, Int16, Int32, UInt16, UInt32)
- Đơn vị (tùy chọn)
- Phạm vi giá trị (tùy chọn)
- Function Code (FC03/FC04)
- Thứ tự hiển thị
- Mô tả (tùy chọn)
- Trạng thái hoạt động

### 4. Quản lý dữ liệu đọc (`/admin/DeviceReadings`)

**Chức năng:**
- Xem danh sách dữ liệu đọc với phân trang
- Lọc dữ liệu theo thiết bị, tham số, thời gian
- Thêm dữ liệu đọc thủ công
- Chỉnh sửa dữ liệu đọc
- Xóa dữ liệu đọc

**Thông tin dữ liệu đọc:**
- Thiết bị
- Tham số
- Giá trị
- Thời gian đọc
- Trạng thái hợp lệ
- Thông báo lỗi (nếu có)

**Bộ lọc:**
- Theo thiết bị
- Theo tham số
- Theo khoảng thời gian
- Phân trang (50 bản ghi/trang)

## Lưu ý quan trọng

### Bảo mật
- Tất cả trang admin yêu cầu quyền Admin
- Nếu không có quyền, sẽ được chuyển hướng về trang đăng nhập

### Ràng buộc dữ liệu
- Không thể xóa khu vực đang có thiết bị
- Không thể xóa thiết bị đang có dữ liệu đọc (sẽ xóa cả dữ liệu)
- Không thể xóa tham số đang có dữ liệu đọc (sẽ xóa cả dữ liệu)

### Validation
- IP Address phải đúng định dạng
- Port phải trong khoảng 1-65535
- Slave ID phải trong khoảng 1-255
- Địa chỉ thanh ghi phải trong khoảng 0-65535
- Giá trị tối thiểu/tối đa phải hợp lệ

## Giao diện

Tất cả trang admin sử dụng:
- Bootstrap 5 cho giao diện
- Font Awesome cho icons
- Modal dialogs cho thêm/sửa
- Alert messages cho thông báo
- Responsive design

## Troubleshooting

### Lỗi thường gặp:
1. **"Không tìm thấy..."** - Kiểm tra ID có tồn tại không
2. **"Lỗi validation"** - Kiểm tra dữ liệu đầu vào
3. **"Lỗi database"** - Kiểm tra kết nối database
4. **"Không có quyền"** - Đăng nhập với tài khoản Admin

### Debug:
- Kiểm tra logs trong console
- Kiểm tra database connection
- Kiểm tra quyền người dùng 