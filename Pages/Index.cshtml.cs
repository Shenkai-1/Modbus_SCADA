using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;
using PM5320Manager.Services;

namespace PM5320Manager.Pages
{
    [RequireAuthentication]
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly ISessionService _sessionService;

        public IndexModel(ILogger<IndexModel> logger, ISessionService sessionService)
        {
            _logger = logger;
            _sessionService = sessionService;
        }

        public List<DeviceDto> Devices { get; set; } = new();
        public List<DeviceReadingDto> RecentReadings { get; set; } = new();
        public User? CurrentUser { get; set; }
        public bool IsAdmin { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                // Get current user info
                CurrentUser = await _sessionService.GetCurrentUserAsync();
                IsAdmin = await _sessionService.IsAdminAsync();
                
                // Initialize empty data - actual data will be loaded via JavaScript API calls
                _logger.LogInformation("Index page loaded successfully for user: {Username}", CurrentUser?.Username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading index page");
            }
        }
    }
} 