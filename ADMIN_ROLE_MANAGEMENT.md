# Hướng dẫn quản lý Role Admin

## Vấn đề và giải pháp

### Vấn đề ban đầu
- Khi tạo tài khoản mới, role mặc định luôn là "User"
- Chỉ Admin mới có thể thay đổi role của user khác
- Nếu không có Admin nào trong hệ thống, không thể tạo Admin mới

### Giải pháp đã triển khai

#### 1. Cải thiện hệ thống tạo user
- **Thêm property Role vào RegisterViewModel**: Cho phép chỉ định role khi tạo user
- **Sửa AuthService.CreateUserAsync**: Sử dụng role từ model thay vì hardcode "User"
- **Sửa trang Users**: Truyền role từ form vào model khi tạo user

#### 2. Trang tạo Admin đầu tiên
- **Trang CreateFirstAdmin**: Trang đặc biệt để tạo Admin đầu tiên
- **Tự động chuyển hướng**: Khi không có Admin, tự động chuyển đến trang tạo Admin
- **API endpoints**: 
  - `GET /api/auth/has-admin`: Kiểm tra có Admin không
  - `POST /api/auth/create-first-admin`: Tạo Admin đầu tiên

## Cách sử dụng

### Trường hợp 1: Hệ thống chưa có Admin
1. Truy cập bất kỳ trang nào → Tự động chuyển đến `/CreateFirstAdmin`
2. Điền thông tin Admin đầu tiên
3. Hệ thống tạo Admin và chuyển về trang Login
4. Đăng nhập với tài khoản Admin vừa tạo

### Trường hợp 2: Đã có Admin
1. Đăng nhập với tài khoản Admin
2. Truy cập `/Users` để quản lý user
3. Sử dụng nút "Thêm người dùng" để tạo user mới
4. Chọn role phù hợp (User, Operator, Admin) trong dropdown

### Trường hợp 3: Không có Admin (từ trang Users)
1. Truy cập `/Users` (cần đăng nhập trước)
2. Nếu không có Admin nào, sẽ hiển thị nút "Tạo Admin đầu tiên"
3. Click nút để chuyển đến trang tạo Admin

## API Endpoints

### Kiểm tra Admin
```http
GET /api/auth/has-admin
```
**Response:**
```json
true  // Có Admin
false // Không có Admin
```

### Tạo Admin đầu tiên
```http
POST /api/auth/create-first-admin
Content-Type: application/json

{
  "username": "admin",
  "email": "admin@example.com",
  "password": "admin123",
  "firstName": "Admin",
  "lastName": "User"
}
```

## Cấu trúc dữ liệu

### RegisterViewModel (cập nhật)
```csharp
public class RegisterViewModel
{
    public string Username { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }
    public string ConfirmPassword { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Role { get; set; } = "User"; // Mới thêm
}
```

### User Model
```csharp
public class User
{
    public int Id { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Role { get; set; } = "User"; // Admin, User, Operator
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
```

## Bảo mật

### Kiểm tra quyền
- Tất cả các trang Admin đều có `[RequireAdmin]` attribute
- API endpoints cần Admin được bảo vệ bằng `[Authorize]`
- Kiểm tra role trong SessionService.IsAdminAsync()

### Validation
- Username và Email phải unique
- Password tối thiểu 6 ký tự
- Role chỉ được chọn từ: "Admin", "User", "Operator"

## Troubleshooting

### Lỗi thường gặp

1. **"Không thể tạo Admin"**
   - Kiểm tra username/email đã tồn tại chưa
   - Đảm bảo password đủ 6 ký tự

2. **"Bạn không có quyền truy cập"**
   - Đăng nhập với tài khoản Admin
   - Kiểm tra role trong database

3. **"Hệ thống đã có Admin"**
   - Không thể tạo Admin đầu tiên khi đã có Admin
   - Sử dụng trang Users để tạo Admin mới

### Debug
- Kiểm tra log để xem lỗi chi tiết
- Sử dụng API `/api/auth/has-admin` để kiểm tra trạng thái
- Kiểm tra database trực tiếp nếu cần

## Migration

Nếu bạn đang nâng cấp từ phiên bản cũ:
1. Backup database
2. Chạy migration để cập nhật schema
3. Kiểm tra xem có Admin nào không
4. Nếu không có, sử dụng trang CreateFirstAdmin 