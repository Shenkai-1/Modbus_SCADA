using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Models;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    public class CreateFirstAdminModel : PageModel
    {
        private readonly IAuthService _authService;
        private readonly ILogger<CreateFirstAdminModel> _logger;

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public CreateFirstAdminModel(IAuthService authService, ILogger<CreateFirstAdminModel> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                // Check if there are any admin users
                var users = await _authService.GetAllUsersAsync();
                var hasAdminUsers = users.Any(u => u.Role == "Admin");

                if (hasAdminUsers)
                {
                    // If admin users exist, redirect to login
                    return RedirectToPage("/Login", new { message = "Hệ thống đã có Admin. Vui lòng đăng nhập." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin users");
                ErrorMessage = "Có lỗi xảy ra khi kiểm tra hệ thống.";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            try
            {
                // Check if there are any admin users
                var users = await _authService.GetAllUsersAsync();
                var hasAdminUsers = users.Any(u => u.Role == "Admin");

                if (hasAdminUsers)
                {
                    return RedirectToPage("/Login", new { message = "Hệ thống đã có Admin. Vui lòng đăng nhập." });
                }

                var username = Request.Form["Username"].ToString();
                var email = Request.Form["Email"].ToString();
                var firstName = Request.Form["FirstName"].ToString();
                var lastName = Request.Form["LastName"].ToString();
                var password = Request.Form["Password"].ToString();
                var confirmPassword = Request.Form["ConfirmPassword"].ToString();

                // Validate input
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
                {
                    ErrorMessage = "Vui lòng điền đầy đủ thông tin bắt buộc.";
                    return Page();
                }

                if (password != confirmPassword)
                {
                    ErrorMessage = "Mật khẩu xác nhận không khớp.";
                    return Page();
                }

                if (password.Length < 6)
                {
                    ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.";
                    return Page();
                }

                var model = new RegisterViewModel
                {
                    Username = username,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    Password = password,
                    ConfirmPassword = confirmPassword,
                    Role = "Admin" // Force role to Admin for first admin
                };

                var success = await _authService.CreateUserAsync(model);
                if (success)
                {
                    SuccessMessage = "Tạo tài khoản Admin thành công! Bạn có thể đăng nhập ngay bây giờ.";
                    _logger.LogInformation("First admin created: {Username}", username);
                    
                    // Redirect to login after 3 seconds
                    Response.Headers["Refresh"] = "3;url=/Login";
                }
                else
                {
                    ErrorMessage = "Không thể tạo tài khoản Admin. Tên đăng nhập hoặc email đã tồn tại.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra khi tạo tài khoản Admin.";
                _logger.LogError(ex, "Error creating first admin");
            }

            return Page();
        }
    }
} 