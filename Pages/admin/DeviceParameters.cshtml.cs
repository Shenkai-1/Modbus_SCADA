using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Services;

namespace PM5320Manager.Pages.Admin
{
    public class DeviceParametersModel : PageModel
    {
        private readonly ISessionService _sessionService;

        public DeviceParametersModel(ISessionService sessionService)
        {
            _sessionService = sessionService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            // Kiểm tra quyền admin
            var currentUser = await _sessionService.GetCurrentUserAsync();
            if (currentUser == null || currentUser.Role != "Admin")
            {
                return RedirectToPage("/Login");
            }

            return Page();
        }
    }
} 