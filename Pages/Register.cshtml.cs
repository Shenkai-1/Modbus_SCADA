using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Models;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    public class RegisterModel : PageModel
    {
        private readonly IAuthService _authService;
        private readonly ILogger<RegisterModel> _logger;

        [BindProperty]
        public RegisterViewModel RegisterData { get; set; } = new();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public RegisterModel(IAuthService authService, ILogger<RegisterModel> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        public void OnGet()
        {
            // Redirect if already logged in
            // Note: We don't have session service here, so we'll let the user register
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                ErrorMessage = "Vui lòng kiểm tra lại thông tin đăng ký.";
                return Page();
            }

            try
            {
                var createSuccess = await _authService.CreateUserAsync(RegisterData);

                if (createSuccess)
                {
                    SuccessMessage = "Đăng ký tài khoản thành công! Bạn có thể đăng nhập ngay bây giờ.";
                    _logger.LogInformation("User registered successfully: {Username}", RegisterData.Username);
                    
                    // Clear the form
                    RegisterData = new RegisterViewModel();
                    ModelState.Clear();
                    
                    return Page();
                }
                else
                {
                    ErrorMessage = "Tên đăng nhập hoặc email đã tồn tại. Vui lòng chọn thông tin khác.";
                    _logger.LogWarning("Failed registration attempt for username: {Username}", RegisterData.Username);
                    return Page();
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra trong quá trình đăng ký. Vui lòng thử lại.";
                _logger.LogError(ex, "Error during registration for username: {Username}", RegisterData.Username);
                return Page();
            }
        }
    }
} 