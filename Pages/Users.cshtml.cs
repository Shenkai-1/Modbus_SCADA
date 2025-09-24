using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Models;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    [RequireAdmin]
    public class UsersModel : PageModel
    {
        private readonly IAuthService _authService;
        private readonly ISessionService _sessionService;
        private readonly ILogger<UsersModel> _logger;

        public List<UserViewModel> Users { get; set; } = new();
        public int? CurrentUserId { get; set; }
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public UsersModel(
            IAuthService authService, 
            ISessionService sessionService, 
            ILogger<UsersModel> logger)
        {
            _authService = authService;
            _sessionService = sessionService;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            // Check if user is authenticated and is admin
            if (!_sessionService.IsAuthenticated())
            {
                return RedirectToPage("/Login", new { returnUrl = "/Users" });
            }

            var isAdmin = await _sessionService.IsAdminAsync();
            if (!isAdmin)
            {
                ErrorMessage = "Bạn không có quyền truy cập trang này.";
                return RedirectToPage("/Index");
            }

            try
            {
                Users = await _authService.GetAllUsersAsync();
                CurrentUserId = _sessionService.GetCurrentUserId();
                
                // Check if there are any admin users
                var hasAdminUsers = Users.Any(u => u.Role == "Admin");
                if (!hasAdminUsers)
                {
                    ErrorMessage = "Cảnh báo: Không có Admin nào trong hệ thống. Vui lòng tạo ít nhất một tài khoản Admin.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra khi tải danh sách người dùng.";
                _logger.LogError(ex, "Error loading users");
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAddUserAsync()
        {
            if (!await _sessionService.IsAdminAsync())
            {
                return RedirectToPage("/Login");
            }

            try
            {
                var username = Request.Form["Username"].ToString();
                var email = Request.Form["Email"].ToString();
                var firstName = Request.Form["FirstName"].ToString();
                var lastName = Request.Form["LastName"].ToString();
                var password = Request.Form["Password"].ToString();
                var role = Request.Form["Role"].ToString();

                var model = new RegisterViewModel
                {
                    Username = username,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    Password = password,
                    ConfirmPassword = password,
                    Role = role // Add role to model
                };

                var success = await _authService.CreateUserAsync(model);
                if (success)
                {
                    SuccessMessage = "Thêm người dùng thành công!";
                    _logger.LogInformation("Admin added user: {Username} with role: {Role}", username, role);
                }
                else
                {
                    ErrorMessage = "Không thể thêm người dùng. Tên đăng nhập hoặc email đã tồn tại.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra khi thêm người dùng.";
                _logger.LogError(ex, "Error adding user");
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostEditUserAsync()
        {
            if (!await _sessionService.IsAdminAsync())
            {
                return RedirectToPage("/Login");
            }

            try
            {
                var id = int.Parse(Request.Form["Id"].ToString());
                var email = Request.Form["Email"].ToString();
                var firstName = Request.Form["FirstName"].ToString();
                var lastName = Request.Form["LastName"].ToString();
                var role = Request.Form["Role"].ToString();

                var user = await _authService.GetUserByIdAsync(id);
                if (user != null)
                {
                    user.Email = email;
                    user.FirstName = firstName;
                    user.LastName = lastName;
                    user.Role = role;

                    var success = await _authService.UpdateUserAsync(user);
                    if (success)
                    {
                        SuccessMessage = "Cập nhật người dùng thành công!";
                        _logger.LogInformation("Admin updated user: {Id}", id);
                    }
                    else
                    {
                        ErrorMessage = "Không thể cập nhật người dùng.";
                    }
                }
                else
                {
                    ErrorMessage = "Không tìm thấy người dùng.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra khi cập nhật người dùng.";
                _logger.LogError(ex, "Error updating user");
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostResetPasswordAsync()
        {
            if (!await _sessionService.IsAdminAsync())
            {
                return RedirectToPage("/Login");
            }

            try
            {
                var id = int.Parse(Request.Form["Id"].ToString());
                var newPassword = "123456"; // Default password

                var success = await _authService.ResetPasswordAsync(id, newPassword);
                if (success)
                {
                    SuccessMessage = "Reset mật khẩu thành công! Mật khẩu mới: 123456";
                    _logger.LogInformation("Admin reset password for user: {Id}", id);
                }
                else
                {
                    ErrorMessage = "Không thể reset mật khẩu.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra khi reset mật khẩu.";
                _logger.LogError(ex, "Error resetting password");
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteUserAsync()
        {
            if (!await _sessionService.IsAdminAsync())
            {
                return RedirectToPage("/Login");
            }

            try
            {
                var id = int.Parse(Request.Form["Id"].ToString());
                var currentUserId = _sessionService.GetCurrentUserId();

                if (id == currentUserId)
                {
                    ErrorMessage = "Không thể xóa tài khoản của chính mình.";
                    return RedirectToPage();
                }

                var success = await _authService.DeleteUserAsync(id);
                if (success)
                {
                    SuccessMessage = "Xóa người dùng thành công!";
                    _logger.LogInformation("Admin deleted user: {Id}", id);
                }
                else
                {
                    ErrorMessage = "Không thể xóa người dùng.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra khi xóa người dùng.";
                _logger.LogError(ex, "Error deleting user");
            }

            return RedirectToPage();
        }
    }
} 