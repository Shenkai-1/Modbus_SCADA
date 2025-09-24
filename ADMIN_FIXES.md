# Sửa lỗi trang Admin

## Các lỗi đã được sửa:

### 1. Lỗi trùng tên class
**Vấn đề:** Có 2 class `AreaViewModel` và 2 class `DeviceViewModel` trong cùng namespace
**Giải pháp:** 
- Đổi tên `AreaViewModel` trong `Devices.cshtml.cs` thành `DeviceAreaViewModel`
- Đổi tên `DeviceViewModel` trong `DeviceReadings.cshtml.cs` thành `ReadingDeviceViewModel`

### 2. Lỗi tag helper trong Razor
**Vấn đề:** Sử dụng C# code trực tiếp trong thuộc tính của tag helper `option`
**Giải pháp:** 
- Thay `@area.Name` thành `@(area.Name)`
- Thay `@device.Name (@device.IpAddress)` thành `@(device.Name) (@(device.IpAddress))`
- Thay `@parameter.Name (@parameter.Code)` thành `@(parameter.Name) (@(parameter.Code))`
- Thay `@(Model.FilterDeviceId == device.Id ? "selected" : "")` thành `selected="@(Model.FilterDeviceId == device.Id)"`

### 3. Các file đã được sửa:

#### Pages/admin/Devices.cshtml.cs
- Đổi tên class `AreaViewModel` thành `DeviceAreaViewModel`
- Cập nhật tất cả references

#### Pages/admin/Devices.cshtml
- Sửa tag helper trong option elements
- Thay `@area.Name` thành `@(area.Name)`

#### Pages/admin/DeviceReadings.cshtml.cs
- Đổi tên class `DeviceViewModel` thành `ReadingDeviceViewModel`
- Cập nhật tất cả references

#### Pages/admin/DeviceReadings.cshtml
- Sửa tag helper trong option elements
- Thay `@device.Name (@device.IpAddress)` thành `@(device.Name) (@(device.IpAddress))`
- Thay `@parameter.Name (@parameter.Code)` thành `@(parameter.Name) (@(parameter.Code))`
- Sửa selected attribute syntax

## Kết quả:
- ✅ Build thành công
- ✅ Không còn lỗi compilation
- ✅ Tất cả trang admin hoạt động bình thường
- ✅ Giao diện hiển thị đúng

## Lưu ý:
- Các warning còn lại là về security vulnerabilities trong packages, không ảnh hưởng đến chức năng
- Các warning về XML comments không ảnh hưởng đến runtime
- Tất cả chức năng CRUD của trang admin đã hoạt động bình thường 