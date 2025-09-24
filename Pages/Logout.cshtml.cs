using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    public class LogoutModel : PageModel
    {
        private readonly ISessionService _sessionService;
        private readonly ILogger<LogoutModel> _logger;

        public LogoutModel(ISessionService sessionService, ILogger<LogoutModel> logger)
        {
            _sessionService = sessionService;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var username = HttpContext.Session.GetString("Username") ?? "Unknown";
                
                // Logout user via session service
                await _sessionService.LogoutAsync();
                
                // Clear all session data
                HttpContext.Session.Clear();
                
                // Clear any authentication cookies
                foreach (var cookie in HttpContext.Request.Cookies.Keys)
                {
                    HttpContext.Response.Cookies.Delete(cookie);
                }
                
                _logger.LogInformation("User {Username} logged out successfully via page", username);
                
                // Add success message
                TempData["SuccessMessage"] = "Đăng xuất thành công!";
                
                return RedirectToPage("/Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout via page");
                
                // Force clear session even if error occurs
                HttpContext.Session.Clear();
                
                // Still redirect to login even if there's an error
                TempData["InfoMessage"] = "Phiên đăng nhập đã được xóa.";
                
                return RedirectToPage("/Login");
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            return await OnGetAsync();
        }
    }
} 