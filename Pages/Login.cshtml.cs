using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Models;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    public class LoginModel : PageModel
    {
        private readonly ISessionService _sessionService;
        private readonly IAuthService _authService;
        private readonly ILogger<LoginModel> _logger;

        [BindProperty]
        public LoginViewModel LoginData { get; set; } = new();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public LoginModel(ISessionService sessionService, IAuthService authService, ILogger<LoginModel> logger)
        {
            _sessionService = sessionService;
            _authService = authService;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            // Redirect if already logged in
            if (_sessionService.IsAuthenticated())
            {
                Response.Redirect("/");
                return Page();
            }

            try
            {
                // Check if there are any admin users
                var users = await _authService.GetAllUsersAsync();
                var hasAdminUsers = users.Any(u => u.Role == "Admin");

                if (!hasAdminUsers)
                {
                    // If no admin users exist, redirect to create first admin
                    return RedirectToPage("/CreateFirstAdmin");
                }

                // Check for success message from CreateFirstAdmin
                var message = Request.Query["message"].ToString();
                if (!string.IsNullOrEmpty(message))
                {
                    SuccessMessage = message;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin users");
                // Continue with normal login if there's an error
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                ErrorMessage = "Vui lòng kiểm tra lại thông tin đăng nhập.";
                return Page();
            }

            try
            {
                var loginSuccess = await _sessionService.LoginAsync(
                    LoginData.Username, 
                    LoginData.Password, 
                    LoginData.RememberMe);

                if (loginSuccess)
                {
                    _logger.LogInformation("User logged in successfully: {Username}", LoginData.Username);
                    
                    // Redirect to the page they were trying to access or home
                    var returnUrl = Request.Query["returnUrl"].ToString();
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    
                    return RedirectToPage("/Index");
                }
                else
                {
                    ErrorMessage = "Tên đăng nhập hoặc mật khẩu không đúng.";
                    _logger.LogWarning("Failed login attempt for username: {Username}", LoginData.Username);
                    return Page();
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Có lỗi xảy ra trong quá trình đăng nhập. Vui lòng thử lại.";
                _logger.LogError(ex, "Error during login for username: {Username}", LoginData.Username);
                return Page();
            }
        }
    }
} 